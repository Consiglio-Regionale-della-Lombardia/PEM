/*
 * Copyright (C) 2019 Consiglio Regionale della Lombardia
 * SPDX-License-Identifier: AGPL-3.0-or-later
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <http://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Caching;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using AutoMapper;
using PortaleRegione.API.Controllers;
using PortaleRegione.Common;
using PortaleRegione.Contracts;
using PortaleRegione.Crypto;
using PortaleRegione.Domain;
using PortaleRegione.DTO.Domain;
using PortaleRegione.DTO.Domain.Essentials;
using PortaleRegione.DTO.Enum;
using PortaleRegione.DTO.Routes;
using PortaleRegione.GestioneStampe;
using PortaleRegione.Logger;
using QRCoder;

namespace PortaleRegione.BAL
{
    public class BaseLogic
    {
        // #1674
        private static readonly Regex RegexTitolo =
            new Regex(@"<h([1-6])\b[^>]*>(.*?)</h\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        private static readonly Regex RegexBloccoAnnidato =
            new Regex(@"<(p|div|table|ul|ol)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        private static readonly Regex RegexTagHtml = new Regex("<[^>]+>", RegexOptions.Singleline);

        // #1700
        private static readonly Regex RegexTabella =
            new Regex(@"(<table\b[^>]*>)(.*)</table\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        private static readonly Regex RegexSezioneTabella =
            new Regex(@"</?(thead|tbody|tfoot)\b[^>]*>", RegexOptions.IgnoreCase);

        private readonly MemoryCache memoryCache = MemoryCache.Default;
        internal AttiLogic _logicAtti;
        internal AttiFirmeLogic _logicAttiFirme;
        internal DASILogic _logicDasi;
        internal EmendamentiLogic _logicEm;
        internal FirmeLogic _logicFirme;
        internal PersoneLogic _logicPersona;
        internal SeduteLogic _logicSedute;
        internal UtilsLogic _logicUtil;
        internal IUnitOfWork _unitOfWork;
        // Mapper risolto via Unity, valorizzato dai costruttori delle Logic figlie
        internal IMapper _mapper;

        internal List<PersonaLightDto> Users
        {
            get
            {
                if (memoryCache.Contains(BALConstants.USERS_IN_DATABASE))
                    return memoryCache.Get(BALConstants.USERS_IN_DATABASE) as List<PersonaLightDto>;

                return new List<PersonaLightDto>();
            }
            set => memoryCache.Add(BALConstants.USERS_IN_DATABASE, value, DateTimeOffset.UtcNow.AddHours(1));
        }

        internal List<GruppiDto> Groups
        {
            get
            {
                if (memoryCache.Contains(BALConstants.GROUPS_IN_DATABASE))
                    return memoryCache.Get(BALConstants.GROUPS_IN_DATABASE) as List<GruppiDto>;

                return new List<GruppiDto>();
            }
            set => memoryCache.Add(BALConstants.GROUPS_IN_DATABASE, value, DateTimeOffset.UtcNow.AddHours(1));
        }


        internal void GetUsersInDb()
        {
            if (Users.Any())
                return;
            var task_op = Task.Run(async () => await _unitOfWork.Persone.GetAll());
            var personeInDb = task_op.Result;
            var personeInDbLight = personeInDb.Select(_mapper.Map<View_UTENTI, PersonaLightDto>).ToList();

            Users = personeInDbLight;
        }

        internal void GetGroupsInDb()
        {
            if (Groups.Any())
                return;
            var task_op = Task.Run(async () => await _unitOfWork.Gruppi.GetAllWithGiunta());
            var personeInDb = task_op.Result;
            var personeInDbLight = personeInDb.Select(_mapper.Map<View_gruppi_politici_con_giunta, GruppiDto>).ToList();

            Groups = personeInDbLight;
        }

        // #1724 Users e Groups si ricaricano una volta l'ora: un'utenza o un gruppo nati dopo l'ultimo
        // caricamento mancano dalla cache anche se sono nel DB. Su una mancanza la riga si legge dal DB.
        internal async Task<PersonaLightDto> TrovaUtente(Guid? uid)
        {
            if (!uid.HasValue)
                return null;

            var utente = Users.FirstOrDefault(p => p.UID_persona == uid.Value);
            if (utente != null)
                return utente;

            var utenteInDb = await _unitOfWork.Persone.Get(uid.Value);
            return utenteInDb == null ? null : _mapper.Map<View_UTENTI, PersonaLightDto>(utenteInDb);
        }

        internal async Task<PersonaLightDto> LeggiUtente(Guid? uid)
        {
            return await TrovaUtente(uid) ?? throw new InvalidOperationException($"Utente {uid} non trovato");
        }

        internal async Task<GruppiDto> LeggiGruppo(int id_gruppo)
        {
            var gruppo = Groups.FirstOrDefault(g => g.id_gruppo == id_gruppo);
            if (gruppo != null)
                return gruppo;

            var gruppoInDb = await _unitOfWork.Gruppi.Get(id_gruppo);
            if (gruppoInDb == null)
                throw new InvalidOperationException($"Gruppo {id_gruppo} non trovato");

            return _mapper.Map<View_gruppi_politici_con_giunta, GruppiDto>(gruppoInDb);
        }


        internal string ByteArrayToFile(byte[] byteArray)
        {
            try
            {
                var root = AppSettingsConfiguration.PercorsoCompatibilitaDocumenti;
                if (!Directory.Exists(root)) Directory.CreateDirectory(root);

                var fileName = DateTime.Now.Ticks + ".pdf";
                var path = Path.Combine(root, fileName);

                using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
                fs.Write(byteArray, 0, byteArray.Length);
                return fileName;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Exception caught in process: {0}", ex);
                return string.Empty;
            }
        }

        internal async Task<HttpResponseMessage> ComposeFileResponse(string path)
        {
            var stream = new MemoryStream();
            using (var fileStream = new FileStream(path, FileMode.Open))
            {
                await fileStream.CopyToAsync(stream);
            }

            stream.Position = 0;
            var result = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(stream.GetBuffer())
            };
            result.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = Path.GetFileName(path)
            };
            var extension = Path.GetExtension(path).ToLowerInvariant();
            var contentType = Utility.GetContentTypeFromExtension(extension);
            
            result.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            result.Content.Headers.Add("X-Content-Type-Options", "nosniff");

            return result;
        }

        internal HttpResponseMessage ComposeFileResponse(byte[] content, string filename)
        {
            var result = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(content)
            };
            result.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = filename.Replace(' ', '_').Replace("'", "_")
            };
            var extension = Path.GetExtension(filename).ToLowerInvariant();
            var contentType = Utility.GetContentTypeFromExtension(extension);
            result.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            result.Content.Headers.Add("X-Content-Type-Options", "nosniff");

            return result;
        }

        public HttpResponseMessage Download(string path)
        {
            var complete_path = Path.Combine(
                AppSettingsConfiguration.PercorsoCompatibilitaDocumenti,
                Path.GetFileName(path));

            if (!path.Contains("~"))
                complete_path = Path.Combine(
                    AppSettingsConfiguration.PercorsoCompatibilitaDocumenti,
                    path);

            var result = Utility.ComposeFileResponse(complete_path);
            return result;
        }

        internal string GetNomeEM(EmendamentiDto emendamento, EmendamentiDto riferimento)
        {
            try
            {
                var result = string.Empty;
                if (emendamento.Rif_UIDEM.HasValue == false)
                {
                    //EMENDAMENTO
                    if (!string.IsNullOrEmpty(emendamento.N_EM))
                        result = "EM " + CryptoHelper.DecryptString(emendamento.N_EM, AppSettingsConfiguration.masterKey);
                    else
                        result = "TEMP " + emendamento.Progressivo;
                }
                else
                {
                    //SUB EMENDAMENTO

                    if (!string.IsNullOrEmpty(emendamento.N_SUBEM))
                        result = "SUBEM " +
                                 CryptoHelper.DecryptString(emendamento.N_SUBEM, AppSettingsConfiguration.masterKey);
                    else
                        result = "SUBEM TEMP " + emendamento.SubProgressivo;

                    result = $"{result} all' {riferimento.N_EM}";
                }

                return result;
            }
            catch (Exception e)
            {
                Log.Error("GetNomeEM", e);
                throw e;
            }
        }

        internal string GetNomeEM(EM emendamento, EM riferimento)
        {
            return GetNomeEM(_mapper.Map<EM, EmendamentiDto>(emendamento),
                _mapper.Map<EM, EmendamentiDto>(riferimento));
        }

        internal string GetNome(string nAtto, int? progressivo)
        {
            progressivo ??= 0;
            var result = string.Empty;

            if (!string.IsNullOrEmpty(nAtto))
            {
                result = CryptoHelper.DecryptString(nAtto, AppSettingsConfiguration.masterKey);
                if (result.Contains("_")) result = result.Split('_')[1];
            }
            else
            {
                result = "TEMP " + progressivo;
            }

            return result;
        }

        internal string GetFirmatariEM(IEnumerable<FirmeDto> firme)
        {
            if (firme == null) return string.Empty;

            var firmeDtos = firme.ToList();
            if (!firmeDtos.Any()) return string.Empty;

            var result = firmeDtos.Select(item => string.IsNullOrEmpty(item.Data_ritirofirma)
                    ? $"<label style='font-size:12px'>{item.FirmaCert}, {item.Data_firma}</label><br/>"
                    : $"<div style='text-decoration:line-through;'><label style='font-size:12px'>{item.FirmaCert}, {item.Data_firma} ({item.Data_ritirofirma})</label></div><br/>")
                .ToList();

            return result.Aggregate((i, j) => i + j);
        }

        internal string GetTemplate(TemplateTypeEnum templateType, bool dasi = false)
        {
            var path = "";
            if (dasi == false)
                switch (templateType)
                {
                    case TemplateTypeEnum.PDF:
                    case TemplateTypeEnum.HTML_PDF:
                        path = HttpContext.Current.Server.MapPath("~/templates/template_pdf.html");
                        break;
                    case TemplateTypeEnum.PDF_COPERTINA:
                        path = HttpContext.Current.Server.MapPath("~/templates/template_pdf_copertina.html");
                        break;
                    case TemplateTypeEnum.MAIL:
                        path = HttpContext.Current.Server.MapPath("~/templates/template_mail.html");
                        break;
                    case TemplateTypeEnum.HTML:
                        path = HttpContext.Current.Server.MapPath("~/templates/template_html.html");
                        break;
                    case TemplateTypeEnum.FIRMA:
                        path = HttpContext.Current.Server.MapPath("~/templates/template_firma.html");
                        break;
                    case TemplateTypeEnum.HTML_MODIFICABILE:
                        path = HttpContext.Current.Server.MapPath(
                            "~/templates/template_html_testomodificabile.html");
                        break;
                    case TemplateTypeEnum.INDICE_DASI:
                        path = HttpContext.Current.Server.MapPath(
                            "~/templates/dasi/template_indice.html");
                        break;
                }
            else
                switch (templateType)
                {
                    case TemplateTypeEnum.PDF:
                    case TemplateTypeEnum.HTML_PDF:
                        path = HttpContext.Current.Server.MapPath("~/templates/dasi/template_pdf.html");
                        break;
                    case TemplateTypeEnum.PDF_COPERTINA:
                        path = HttpContext.Current.Server.MapPath("~/templates/dasi/template_pdf_copertina.html");
                        break;
                    case TemplateTypeEnum.MAIL:
                        path = HttpContext.Current.Server.MapPath("~/templates/dasi/template_mail.html");
                        break;
                    case TemplateTypeEnum.HTML:
                        path = HttpContext.Current.Server.MapPath("~/templates/dasi/template_html.html");
                        break;
                    case TemplateTypeEnum.FIRMA:
                        path = HttpContext.Current.Server.MapPath("~/templates/dasi/template_firma.html");
                        break;
                    case TemplateTypeEnum.HTML_MODIFICABILE:
                        path = HttpContext.Current.Server.MapPath(
                            "~/templates/dasi/template_html_testomodificabile.html");
                        break;
                    case TemplateTypeEnum.INDICE_DASI:
                        path = HttpContext.Current.Server.MapPath(
                            "~/templates/dasi/template_indice.html");
                        break;
                    case TemplateTypeEnum.REPORT_HEADER_DEFAULT:
                        path = HttpContext.Current.Server.MapPath(
                            "~/templates/dasi/template_report_header_default.html");
                        break;
                    case TemplateTypeEnum.REPORT_ITEM_CARD:
                        path = HttpContext.Current.Server.MapPath(
                            "~/templates/dasi/template_report_item_card.html");
                        break;
                }

            var result = File.ReadAllText(path);

            return result;
        }

        /// <summary>
        ///     #1674: nella conversione in Word i titoli che non producono testo mandano in eccezione
        ///     HtmlToOpenXml. Capita con l'HTML incollato da Word, dove un h1..h6 puo' essere vuoto
        ///     oppure contenere un blocco annidato. Il titolo viene chiuso prima del blocco - come fa
        ///     il parser dei browser - e scartato se resta senza testo, cosi' il documento rispecchia
        ///     quello che si vede a video.
        /// </summary>
        internal static string NormalizzaTitoliPerWord(string body)
        {
            if (string.IsNullOrEmpty(body)) return body;

            return RegexTitolo.Replace(body, titolo =>
            {
                var contenuto = titolo.Groups[2].Value;
                var tagApertura = titolo.Value.Substring(0, titolo.Value.IndexOf('>') + 1);

                var blocco = RegexBloccoAnnidato.Match(contenuto);
                var testa = blocco.Success ? contenuto.Substring(0, blocco.Index) : contenuto;
                var coda = blocco.Success ? contenuto.Substring(blocco.Index) : string.Empty;

                var testo = RegexTagHtml.Replace(testa, "").Replace("&nbsp;", " ").Trim();
                if (testo.Length == 0) return coda;

                return $"{tagApertura}{testa}</h{titolo.Groups[1].Value}>{coda}";
            });
        }

        /// <summary>
        ///     #1700: l'editor dei template salva la testata di una griglia come tabella intera. Dentro
        ///     la tabella del report diventa una tabella annidata fuori da ogni cella, su cui HtmlToOpenXml
        ///     va in eccezione. Restano le sole righe; il tag di apertura torna in tagTabella perche'
        ///     bordi e spaziature scelti nel template valgano per la tabella del report.
        /// </summary>
        internal static string RigheDellaGriglia(string html, out string tagTabella)
        {
            tagTabella = null;
            if (string.IsNullOrEmpty(html)) return html;

            var tabella = RegexTabella.Match(html);
            if (!tabella.Success) return html;

            tagTabella = tabella.Groups[1].Value;
            return RegexSezioneTabella.Replace(tabella.Groups[2].Value, string.Empty);
        }

        internal void GetBodyTemporaneo(EmendamentiDto emendamento, AttiDto atto, ref string body)
        {
            if (!string.IsNullOrEmpty(emendamento.EM_Certificato)) return;
            //EM TEMPORANEO
            body = body.Replace("{lblTitoloPDLEMView}",
                $"PROGETTO DI LEGGE N.{atto.NAtto}");
            body = body.Replace("{lblSubTitoloPDLEMView}", atto.Oggetto);
            body = body.Replace("{lblTipoParteEMView}",
                $"Tipo: {emendamento.TIPI_EM.Tipo_EM}<br/>{Utility.GetParteEM(emendamento)}");
            body = body.Replace("{lblEffettiFinanziari}",
                Utility.EffettiFinanziariEM(emendamento.EffettiFinanziari));

            var body_orig = Utility.CleanWordText(emendamento.TestoEM_originale);
            var body_rel_orig = Utility.CleanWordText(emendamento.TestoREL_originale);

            body = body.Replace("{lblTestoEMView}", body_orig);
            body = !string.IsNullOrEmpty(emendamento.TestoREL_originale)
                ? body.Replace("{lblTestoRelEMView}",
                    "<b>RELAZIONE ILLUSTRATIVA</b><br />" + body_rel_orig)
                : body.Replace("{lblTestoRelEMView}", string.Empty);

            var allegato_generico = string.Empty;
            var allegato_tecnico = string.Empty;

            #region Allegato Tecnico

            //Allegato Tecnico
            if (!string.IsNullOrEmpty(emendamento.PATH_AllegatoTecnico))
                allegato_tecnico =
                    $"<div class=\"chip white black-text\"><a class='blue-text' href='{AppSettingsConfiguration.URL_API}/{ApiRoutes.PEM.Emendamenti.DownloadDoc}?path={emendamento.PATH_AllegatoTecnico}' target='_blank'>SCARICA ALLEGATO TECNICO</a></div>";

            #endregion

            #region Allegato Generico

            //Allegato Generico
            if (!string.IsNullOrEmpty(emendamento.PATH_AllegatoGenerico))
                allegato_generico =
                    $"<div class=\"chip white black-text\"><a class='blue-text' href='{AppSettingsConfiguration.URL_API}/{ApiRoutes.PEM.Emendamenti.DownloadDoc}?path={emendamento.PATH_AllegatoGenerico}' target='_blank'>SCARICA ALLEGATO GENERICO</a></div>";

            #endregion

            body = body.Replace("{lblAllegati}", allegato_tecnico + allegato_generico);
        }

        internal void GetBodyTemporaneo(AttoDASIDto atto, bool privacy, ref string body)
        {
            if (atto.Tipo == (int)TipoAttoEnum.ODG)
            {
                body = body.Replace("{ODG_RIFERIMENTO_COMMENTO_START}", "");
                body = body.Replace("{ODG_RIFERIMENTO_COMMENTO_END}", "");

                body = body.Replace("{lblTitoloPDLEMView}", atto.ODG_Atto_PEM);
                if (!string.IsNullOrEmpty(atto.ODG_Atto_Oggetto_PEM))
                    body = body.Replace("{lblSubTitoloPDLEMView}", $"\"{atto.ODG_Atto_Oggetto_PEM}\"");
                else
                    body = body.Replace("{lblSubTitoloPDLEMView}", string.Empty);
            }
            else
            {
                body = body.Replace("{ODG_RIFERIMENTO_COMMENTO_START}", "<!--");
                body = body.Replace("{ODG_RIFERIMENTO_COMMENTO_END}", "-->");
            }

            if (atto.Tipo == (int)TipoAttoEnum.RIS)
            {
                body = body.Replace("{PROPONENTI_COMMENTO_START}", "");
                body = body.Replace("{PROPONENTI_COMMENTO_END}", "");
                body = body.Replace("{lblProponentiATTOView}",
                    atto.CommissioniProponenti.Select(s => s.descr).Aggregate((i, j) => i + "<br>" + j));

                if (atto.UIDPersonaRelatore1.HasValue)
                {
                    body = body.Replace("{RELATORE1_COMMENTO_START}", "");
                    body = body.Replace("{RELATORE1_COMMENTO_END}", "");
                    body = body.Replace("{RELATORE1}", atto.PersonaRelatore1.DisplayName);
                }
                else
                {
                    body = body.Replace("{RELATORE1_COMMENTO_START}", "<!--");
                    body = body.Replace("{RELATORE1_COMMENTO_END}", "-->");
                }

                if (atto.UIDPersonaRelatore2.HasValue)
                {
                    body = body.Replace("{RELATORE2_COMMENTO_START}", "");
                    body = body.Replace("{RELATORE2_COMMENTO_END}", "");
                    body = body.Replace("{RELATORE2}", atto.PersonaRelatore2.DisplayName);
                }
                else
                {
                    body = body.Replace("{RELATORE2_COMMENTO_START}", "<!--");
                    body = body.Replace("{RELATORE2_COMMENTO_END}", "-->");
                }

                if (atto.UIDPersonaRelatoreMinoranza.HasValue)
                {
                    body = body.Replace("{RELATOREMINORANZA_COMMENTO_START}", "");
                    body = body.Replace("{RELATOREMINORANZA_COMMENTO_END}", "");
                    body = body.Replace("{RELATOREMINORANZA}", atto.PersonaRelatoreMinoranza.DisplayName);
                }
                else
                {
                    body = body.Replace("{RELATOREMINORANZA_COMMENTO_START}", "<!--");
                    body = body.Replace("{RELATOREMINORANZA_COMMENTO_END}", "-->");
                }

                body = body.Replace("{DEFAULT_INTESTAZIONE}", "");
                body = body.Replace("{DEFAULT_INTESTAZIONE_ALIGN}", "center");
            }
            else
            {
                body = body.Replace("{PROPONENTI_COMMENTO_START}", "<!--");
                body = body.Replace("{PROPONENTI_COMMENTO_END}", "-->");

                body = body.Replace("{RELATORE1_COMMENTO_START}", "<!--");
                body = body.Replace("{RELATORE1_COMMENTO_END}", "-->");
                body = body.Replace("{RELATORE2_COMMENTO_START}", "<!--");
                body = body.Replace("{RELATORE2_COMMENTO_END}", "-->");
                body = body.Replace("{RELATOREMINORANZA_COMMENTO_START}", "<!--");
                body = body.Replace("{RELATOREMINORANZA_COMMENTO_END}", "-->");

                body = body.Replace("{DEFAULT_INTESTAZIONE}", "Al Presidente del Consiglio regionale della Lombardia");
                body = body.Replace("{DEFAULT_INTESTAZIONE_ALIGN}", "right-align");
            }

            if (atto.Tipo == (int)TipoAttoEnum.MOZ
                || atto.Tipo == (int)TipoAttoEnum.ODG
                || atto.Tipo == (int)TipoAttoEnum.RIS)
            {
                body = body.Replace("{TIPO_RISPOSTA_COMMENTO_START}", "<!--");
                body = body.Replace("{TIPO_RISPOSTA_COMMENTO_END}", "-->");
            }
            else
            {
                body = body.Replace("{TIPO_RISPOSTA_COMMENTO_START}", "");
                body = body.Replace("{TIPO_RISPOSTA_COMMENTO_END}", "");
                body = body.Replace("{lblTipoRispostaATTOView}",
                    DASIHelper.GetDescrizioneRisposta((TipoRispostaEnum)atto.IDTipo_Risposta, atto.Organi));
            }

            var oggetto = atto.Oggetto;
            var premesse = atto.Premesse;
            var richieste = atto.Richiesta;

            if (privacy)
            {
                oggetto = atto.OggettoView();
                if (!string.IsNullOrEmpty(atto.Premesse_Modificato)) premesse = atto.Premesse_Modificato;
                if (!string.IsNullOrEmpty(atto.Richiesta_Modificata)) richieste = atto.Richiesta_Modificata;
            }

            body = body.Replace("{lblSubTitoloATTOView}", oggetto);
            body = body.Replace("{lblPremesseATTOView}", premesse);
            body = body.Replace("{lblRichiestaATTOView}", richieste);

            var allegato_generico = new StringBuilder();

            // #1624 - nel corpo dell'atto vanno inclusi solo gli allegati parte integrante
            // marcati come pubblici: UOLA puo' inibirne la pubblicazione togliendo la spunta.
            if (atto.Documenti.Any())
                if (atto.Documenti.Any(d => d.TipoEnum == TipoDocumentoEnum.TESTO_ALLEGATO && d.Pubblico))
                    foreach (var doc in atto.Documenti.Where(d => d.TipoEnum == TipoDocumentoEnum.TESTO_ALLEGATO && d.Pubblico))
                        allegato_generico.AppendLine(
                            $"<tr class=\"left-border\" style=\"border-bottom: 1px solid !important\"><td colspan='2' style='text-align:left;padding-left:10px'><a class='blue-text' href='{doc.Link}' target='_blank'>SCARICA - {doc.Titolo}</a></td></tr>");

            body = body.Replace("{lblAllegati}", allegato_generico.ToString());
        }

        protected void GetBody(EmendamentiDto emendamento, AttiDto atto, List<FirmeDto> firme,
            PersonaDto currentUser,
            bool enableQrCode,
            ref string body)
        {
            body = body.Replace("{lblTitoloEMView}", emendamento.N_EM);
            body = body.Replace("{StatoEMView}", emendamento.STATI_EM.Stato);
            var testo_deposito = string.Empty;
            if (emendamento.IDStato >= (int)StatiEnum.Depositato)
                testo_deposito = $"Presentato il {emendamento.DataDeposito}";
            body = body.Replace("{DepositatoEMView}", testo_deposito);

            body = body.Replace("{STATO}", emendamento.STATI_EM.Stato.ToUpper());
            // #1622 - carta bianca: se richiesto, l'intestazione non riporta il gruppo politico
            body = body.Replace("{GRUPPO_POLITICO}",
                emendamento.NascondiGruppo ? "" : emendamento.gruppi_politici.nome_gruppo);
            body = body.Replace("{nomePiattaforma}", AppSettingsConfiguration.Titolo);
            
            var logoBase64 = PdfCssProvider.GetLogoBase64();
            body = body.Replace("{urlLogo}", logoBase64);

            if (string.IsNullOrEmpty(emendamento.EM_Certificato))
            {
                //EM TEMPORANEO
                var bodyTemp = GetTemplate(TemplateTypeEnum.FIRMA);
                GetBodyTemporaneo(emendamento, atto, ref bodyTemp);
                body = body.Replace("{ltEMView}", bodyTemp);
                body = body.Replace("{ltTestoModificabile}", "").Replace("{TESTOMOD_COMMENTO_START}", "<!--")
                    .Replace("{TESTOMOD_COMMENTO_END}", "-->");
                body = body.Replace("{lblFattoProprioDa}", "").Replace("{FATTOPROPRIO_COMMENTO_START}", "<!--")
                    .Replace("{FATTOPROPRIO_COMMENTO_END}", "-->");
            }
            else
            {
                var body_cert = Utility.CleanWordText(emendamento.EM_Certificato);
                body = body.Replace("{ltEMView}", body_cert);

                #region Emendamento Fatto Proprio Da

                body = emendamento.UIDPersonaProponenteOLD.HasValue
                    ? body.Replace("{lblFattoProprioDa}",
                            $"L'emendamento ritirato è stato fatto proprio da {emendamento.PersonaProponente.DisplayName}")
                        .Replace("{FATTOPROPRIO_COMMENTO_START}", string.Empty)
                        .Replace("{FATTOPROPRIO_COMMENTO_END}", string.Empty)
                    : body.Replace("{lblFattoProprioDa}", string.Empty)
                        .Replace("{FATTOPROPRIO_COMMENTO_START}", "<!--")
                        .Replace("{FATTOPROPRIO_COMMENTO_END}", "-->");

                #endregion

                #region Testo Modificabile

                body = !string.IsNullOrEmpty(emendamento.TestoEM_Modificabile)
                    ? body.Replace("{ltTestoModificabile}", emendamento.TestoEM_Modificabile)
                        .Replace("{TESTOMOD_COMMENTO_START}", string.Empty)
                        .Replace("{TESTOMOD_COMMENTO_END}", string.Empty)
                    : body.Replace("{ltTestoModificabile}", string.Empty)
                        .Replace("{TESTOMOD_COMMENTO_START}", "<!--")
                        .Replace("{TESTOMOD_COMMENTO_END}", "-->");

                #endregion
            }

            #region Firme

            var TemplatefirmeANTE = @"<div>
                             <div style='width:100%;'>
                                      <h6>Firmatari</h6>
                              </div>
                              <div style='text-align:left'>
                                {firme}
                            </div>
                        </div>";

            if (emendamento.IDStato >= (int)StatiEnum.Depositato)
            {
                //DEPOSITATO
                body = body.Replace("{lblDepositoEMView}",
                    firme.Any(s => s.ufficio)
                        ? "Emendamento Presentato d'ufficio"
                        : $"Emendamento Presentato il {emendamento.Timestamp:dd/MM/yyyy HH:mm}");

                var firmeAnte = firme.Select(i => (AttiFirmeDto)i).ToList();

                if (firmeAnte.Any())
                    body = body.Replace("{radGridFirmeView}",
                            TemplatefirmeANTE.Replace("{firme}", GetFirmatari(firmeAnte, "dd/MM/yyyy HH:mm")))
                        .Replace("{FIRMEANTE_COMMENTO_START}", string.Empty)
                        .Replace("{FIRMEANTE_COMMENTO_END}", string.Empty);
                else
                    body = body.Replace("{radGridFirmePostView}", string.Empty)
                        .Replace("{FIRMEANTE_COMMENTO_START}", "<!--").Replace("{FIRMEANTE_COMMENTO_END}", "-->");

                body = body.Replace("{radGridFirmePostView}", string.Empty)
                    .Replace("{FIRME_COMMENTO_START}", "<!--").Replace("{FIRME_COMMENTO_END}", "-->");
            }
            else
            {
                //FIRMATO MA NON DEPOSITATO
                body = body.Replace("{lblDepositoEMView}", string.Empty);
                var firmeAnte = firme.Select(i => (AttiFirmeDto)i);
                var firmatari = GetFirmatari(firmeAnte, "dd/MM/yyyy HH:mm");
                if (!string.IsNullOrEmpty(firmatari))
                {
                    body = body.Replace("{radGridFirmeView}", TemplatefirmeANTE.Replace("{firme}", firmatari))
                        .Replace("{FIRMEANTE_COMMENTO_START}", string.Empty)
                        .Replace("{FIRMEANTE_COMMENTO_END}", string.Empty);
                    body = body.Replace("{radGridFirmePostView}", string.Empty)
                        .Replace("{FIRME_COMMENTO_START}", "<!--")
                        .Replace("{FIRME_COMMENTO_END}", "-->");
                }
                else
                {
                    body = body.Replace("{FIRMEANTE_COMMENTO_START}", "<!--")
                        .Replace("{FIRMEANTE_COMMENTO_END}", "-->");
                    body = body.Replace("{radGridFirmePostView}", string.Empty)
                        .Replace("{FIRME_COMMENTO_START}", "<!--")
                        .Replace("{FIRME_COMMENTO_END}", "-->");
                }
            }

            #endregion

            body = body.Replace("{lblNotePubblicheEMView}",
                    !string.IsNullOrEmpty(emendamento.NOTE_Griglia)
                        ? $"Note: {emendamento.NOTE_Griglia}"
                        : string.Empty)
                .Replace("{NOTE_PUBBLICHE_COMMENTO_START}",
                    !string.IsNullOrEmpty(emendamento.NOTE_Griglia) ? string.Empty : "<!--").Replace(
                    "{NOTE_PUBBLICHE_COMMENTO_END}",
                    !string.IsNullOrEmpty(emendamento.NOTE_Griglia) ? string.Empty : "-->");

            if (currentUser != null)
            {
                if (currentUser.IsSegreteriaAssemblea_Vista &&
                    !string.IsNullOrEmpty(emendamento.NOTE_EM))
                    body = body.Replace("{lblNotePrivateEMView}",
                            $"Note Riservate: {emendamento.NOTE_EM}")
                        .Replace("{NOTEPRIV_COMMENTO_START}", string.Empty)
                        .Replace("{NOTEPRIV_COMMENTO_END}", string.Empty);
                else
                    body = body.Replace("{lblNotePrivateEMView}", string.Empty)
                        .Replace("{NOTEPRIV_COMMENTO_START}", "<!--")
                        .Replace("{NOTEPRIV_COMMENTO_END}", "-->");
            }
            else
            {
                body = body.Replace("{lblNotePrivateEMView}", string.Empty)
                    .Replace("{NOTEPRIV_COMMENTO_START}", "<!--")
                    .Replace("{NOTEPRIV_COMMENTO_END}", "-->");
            }

            var textQr = string.Empty;
            if (enableQrCode)
            {
                var qr_contentString = "data:image/png;base64,{{DATA}}";
                var qrLink = $"{AppSettingsConfiguration.urlPEM_ViewEM}{emendamento.UID_QRCode}";
                var qrGenerator = new QRCodeGenerator();
                var urlPayload = new PayloadGenerator.Url(qrLink);
                var qrData = qrGenerator.CreateQrCode(urlPayload, QRCodeGenerator.ECCLevel.Q);
                var qrCode = new QRCode(qrData);
                using (var qrCodeImage = qrCode.GetGraphic(20))
                {
                    var ms = new MemoryStream();
                    qrCodeImage.Save(ms, ImageFormat.Png);
                    var byteImage = ms.ToArray();
                    qr_contentString =
                        qr_contentString.Replace("{{DATA}}", Convert.ToBase64String(byteImage));
                }

                textQr =
                    $"<img src=\"{qr_contentString}\" style=\"height:80px; width:80px; border=0;\" /><br><label>Collegamento alla piattaforma</label>";
            }

            body = body.Replace("{QRCode}", textQr);
        }

        protected void GetBody(AttoDASIDto atto,
            bool enableQrCode,
            bool privacy,
            bool enableLogo,
            ref string body)
        {
            var firmeDtos = new List<AttiFirmeDto>();
            if (atto.FirmeAnte.Any()) firmeDtos.AddRange(atto.FirmeAnte);

            if (atto.FirmePost.Any()) firmeDtos.AddRange(atto.FirmePost);

            firmeDtos = firmeDtos.OrderBy(f => f.Timestamp.Year)
                .ThenBy(f => f.Timestamp.Month)
                .ThenBy(f => f.Timestamp.Day)
                .ThenBy(f => f.OrdineVisualizzazione)
                .ToList();

            var title = atto.Display;
            if (atto.Non_Passaggio_In_Esame) title += "<br><h6>ODG DI NON PASSAGGIO ALL’ESAME</h6>";

            body = body.Replace("{lblTitoloATTOView}", title);

            // #1519
            if (!atto.NascondiGruppo)
            {
                if (atto.Tipo == (int)TipoAttoEnum.RIS)
                    body = body.Replace("{GRUPPO_POLITICO}", $"{atto.GetLegislatura()} LEGISLATURA <br> {atto.Protocollo}");
                else
                    body = body.Replace("{GRUPPO_POLITICO}", atto.id_gruppo > 0 ? atto.gruppi_politici.nome_gruppo : "");
            }
            else
            {
                body = body.Replace("{GRUPPO_POLITICO}", "");
            }

            body = body.Replace("{nomePiattaforma}", AppSettingsConfiguration.Titolo);
            if (enableLogo)
            {
                body = body.Replace("{LOGO_COMMENTO_START}", "");
                body = body.Replace("{LOGO_COMMENTO_END}", "");

                var logoBase64 = PdfCssProvider.GetLogoBase64();
                body = body.Replace("{urlLogo}", logoBase64);
            }
            else
            {
                body = body.Replace("{LOGO_COMMENTO_START}", "<!--");
                body = body.Replace("{LOGO_COMMENTO_END}", "-->");
            }

            if (privacy || string.IsNullOrEmpty(atto.Atto_Certificato))
            {
                //ATTO NON CERTIFICATO
                var bodyTemp = GetTemplate(TemplateTypeEnum.FIRMA, true);
                GetBodyTemporaneo(atto, privacy, ref bodyTemp);
                body = body.Replace("{ltATTOView}", bodyTemp);
            }
            else
            {
                body = body.Replace("{ltATTOView}", atto.Atto_Certificato);
            }

            #region Firme

            var TemplatefirmeANTE = @"<div>
                             <div style='width:100%;'>
                                      <h6>Firmatari</h6>
                              </div>
                              <div style='text-align:left'>
                                {firme}
                            </div>
                        </div>";

            if (atto.IDStato >= (int)StatiAttoEnum.PRESENTATO)
            {
                //DEPOSITATO
                body = body.Replace("{lblDepositoATTOView}", $"Atto presentato il {atto.DataPresentazione}");
                body = body.Replace("{radGridFirmeView}", firmeDtos.Any() ? TemplatefirmeANTE.Replace("{firme}", GetFirmatari(firmeDtos)) : string.Empty);
                body = body.Replace("{radGridFirmePostView}", string.Empty);
            }
            else
            {
                //FIRMATO MA NON DEPOSITATO
                var firmatari = GetFirmatari(firmeDtos);
                if (!string.IsNullOrEmpty(firmatari))
                {
                    body = body.Replace("{lblDepositoATTOView}", string.Empty);
                    body = body.Replace("{radGridFirmeView}", TemplatefirmeANTE.Replace("{firme}", firmatari));
                    body = body.Replace("{radGridFirmePostView}", string.Empty);
                }
                else
                {
                    body = body.Replace("{lblDepositoATTOView}", string.Empty);
                    body = body.Replace("{radGridFirmeView}", string.Empty);
                    body = body.Replace("{radGridFirmePostView}", string.Empty);
                }
            }

            #endregion

            // #1603
            if (atto.Note != null && atto.Note.Any(n => n.TipoEnum == TipoNotaEnum.GENERALE_PUBBLICA))
                atto.Note_Pubbliche += string.Join("\n",
                    atto.Note
                        .Where(n => n.TipoEnum == TipoNotaEnum.GENERALE_PUBBLICA)
                        .Select(n => n.Nota)
                );

            body = body.Replace("{lblNotePubblicheATTOView}",
                    !string.IsNullOrEmpty(atto.Note_Pubbliche)
                        ? $"{atto.Note_Pubbliche}"
                        : string.Empty)
                .Replace("{NOTE_PUBBLICHE_COMMENTO_START}",
                    !string.IsNullOrEmpty(atto.Note_Pubbliche) ? string.Empty : "<!--")
                .Replace("{NOTE_PUBBLICHE_COMMENTO_END}",
                    !string.IsNullOrEmpty(atto.Note_Pubbliche) ? string.Empty : "-->");

            // #1443
            if (body.Contains("STATO_PREVIEW"))
            {
                var labelStato = Utility.GetText_StatoDASI(atto.IDStato);

                if (atto.TipoChiusuraIter.HasValue && atto.TipoChiusuraIter > 0)
                    labelStato += $" {Utility.GetText_ChiusuraIterDASI(atto.TipoChiusuraIter)}";

                body = body.Replace("{lblStatoPreviewATTOView}",
                        $"<h6><b>{labelStato}</b></h6>")
                    .Replace("{STATO_PREVIEW_COMMENTO_START}", string.Empty)
                    .Replace("{STATO_PREVIEW_COMMENTO_END}", string.Empty);
            }

            var textQr = string.Empty;
            if (enableQrCode)
            {
                var qr_contentString = "data:image/png;base64,{{DATA}}";
                var qrLink =
                    $"{AppSettingsConfiguration.urlDASI_ViewATTO.Replace("{{UIDATTO}}", atto.UIDAtto.ToString())}";
                var qrGenerator = new QRCodeGenerator();
                var urlPayload = new PayloadGenerator.Url(qrLink);
                var qrData = qrGenerator.CreateQrCode(urlPayload, QRCodeGenerator.ECCLevel.Q);
                var qrCode = new QRCode(qrData);
                using (var qrCodeImage = qrCode.GetGraphic(20))
                {
                    var ms = new MemoryStream();
                    qrCodeImage.Save(ms, ImageFormat.Png);
                    var byteImage = ms.ToArray();
                    qr_contentString =
                        qr_contentString.Replace("{{DATA}}", Convert.ToBase64String(byteImage));
                }

                textQr =
                    $"<img src=\"{qr_contentString}\" style=\"height:80px; width:80px; border=0;\" /><br><label>Collegamento alla piattaforma</label>";
            }

            body = body.Replace("{QRCode}", textQr);
        }

        private string GetFirmatari(IEnumerable<AttiFirmeDto> firme, string format = "dd/MM/yyyy")
        {
            try
            {
                if (firme == null) return string.Empty;

                var firmeDtos = firme.ToList();
                if (!firmeDtos.Any()) return string.Empty;

                var result = new List<string>();
                foreach (var attiFirmeDto in firmeDtos)
                {
                    var body = attiFirmeDto.FirmaCert;
                    if (string.IsNullOrEmpty(attiFirmeDto.Data_ritirofirma))
                    {
                        if (!attiFirmeDto.ufficio)
                            body = $"{body}, {Convert.ToDateTime(attiFirmeDto.Data_firma).ToString(format)}";

                        body = $"<label class='black-text'>{body}</label></br>";
                    }
                    else
                    {
                        if (!attiFirmeDto.ufficio)
                            body = $"{body}, {Convert.ToDateTime(attiFirmeDto.Data_firma).ToString(format)}";
                        body =
                            $"<label style='text-decoration:line-through!important;' class='black-text'>{body} ({attiFirmeDto.Data_ritirofirma})</label></br>";
                    }

                    result.Add(body);
                }

                return result.Aggregate((i, j) => i + j);
            }
            catch (Exception e)
            {
                Log.Error("GetFirmatari - DASI", e);
                throw e;
            }
        }

        protected string GetBodyFooterMail()
        {
            return
                $"<br><br>Collegati alla piattaforma <a href=\"{AppSettingsConfiguration.url_CLIENT}\">{AppSettingsConfiguration.NomePiattaforma}</a>";
        }
    }
}