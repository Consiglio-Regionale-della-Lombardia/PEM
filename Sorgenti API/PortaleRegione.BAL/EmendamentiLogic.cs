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

using AutoMapper;
using ExpressionBuilder.Generics;
using Newtonsoft.Json;
using PortaleRegione.BAL.OpenData;
using PortaleRegione.Common;
using PortaleRegione.Contracts;
using PortaleRegione.Domain;
using PortaleRegione.DTO.Domain;
using PortaleRegione.DTO.Domain.Essentials;
using PortaleRegione.DTO.Enum;
using PortaleRegione.DTO.Model;
using PortaleRegione.DTO.Request;
using PortaleRegione.DTO.Response;
using PortaleRegione.GestioneStampe;
using PortaleRegione.Logger;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Office.Word;
using PortaleRegione.BAL.Helpers;
using PortaleRegione.Crypto;

namespace PortaleRegione.BAL
{
    public class EmendamentiLogic : BaseLogic
    {
        /// <summary>
        ///     Stati degli emendamenti trasmessi in OpenData: solo quelli votati in aula
        /// </summary>
        private static readonly StatiEnum[] StatiOpenData =
        {
            StatiEnum.Approvato,
            StatiEnum.Non_Approvato,
            StatiEnum.Approvato_Con_Modifiche
        };

        public EmendamentiLogic(IUnitOfWork unitOfWork, FirmeLogic logicFirme, PersoneLogic logicPersone,
            UtilsLogic logicUtil, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _logicFirme = logicFirme;
            _logicPersona = logicPersone;
            _logicUtil = logicUtil;
            _mapper = mapper;

            GetUsersInDb();
            GetGroupsInDb();
        }

        public async Task ORDINA_EM_TRATTAZIONE(Guid id)
        {
            try
            {
                await _unitOfWork.Emendamenti.ORDINA_EM_TRATTAZIONE(id);
            }
            catch (Exception e)
            {
                Log.Error("Logic - ORDINA_EM_TRATTAZIONE", e);
                throw e;
            }
        }

        public async Task OrdinamentoConcluso(ComandiAzioneModel model, PersonaDto persona)
        {
            try
            {
                var atto = await _unitOfWork.Atti.Get(model.AttoUId);
                var ruolo_segreteria = await _unitOfWork.Ruoli.Get((int)RuoliIntEnum.Segreteria_Assemblea);
                await _logicUtil.InvioMail(new MailModel
                {
                    DA = persona.email,
                    A =
                        $"{ruolo_segreteria.ADGroup.Replace(@"CONSIGLIO\", string.Empty)}@consiglio.regione.lombardia.it",
                    OGGETTO = $"[ORDINAMENTO CONCLUSO] {Utility.GetText_Tipo(atto.IDTipoAtto)} {atto.NAtto}",
                    MESSAGGIO = $"Ordinamento atto concluso da {persona.DisplayName}"
                });
            }
            catch (Exception e)
            {
                Log.Error("Logic - ORDINAMENTO_EM_TRATTAZIONE_CONCLUSO", e);
                throw e;
            }
        }

        public async Task UP_EM_TRATTAZIONE(Guid id)
        {
            try
            {
                await _unitOfWork.Emendamenti.UP_EM_TRATTAZIONE(id);
            }
            catch (Exception e)
            {
                Log.Error("Logic - UP_EM_TRATTAZIONE", e);
                throw e;
            }
        }

        public async Task DOWN_EM_TRATTAZIONE(Guid id)
        {
            try
            {
                await _unitOfWork.Emendamenti.DOWN_EM_TRATTAZIONE(id);
            }
            catch (Exception e)
            {
                Log.Error("Logic - DOWN_EM_TRATTAZIONE", e);
                throw e;
            }
        }

        public async Task SPOSTA_EM_TRATTAZIONE(Guid id, int pos)
        {
            try
            {
                await _unitOfWork.Emendamenti.SPOSTA_EM_TRATTAZIONE(id, pos);
            }
            catch (Exception e)
            {
                Log.Error("Logic - SPOSTA_EM_TRATTAZIONE", e);
                throw e;
            }
        }

        public async Task<EmendamentiFormModel> ModelloNuovoEM(ATTI atto, Guid? em_riferimentoUId, PersonaDto persona)
        {
            try
            {
                var sub_em = em_riferimentoUId != Guid.Empty;

                var result = new EmendamentiFormModel
                {
                    CurrentUser = persona
                };
                var emendamento = new EmendamentiDto();

                var isGiunta = persona.IsGiunta;

                var progressivo = persona.IsSegreteriaAssemblea
                                  || persona.IsPresidente
                    ? 1
                    : await _unitOfWork.Emendamenti.GetProgressivo(atto.UIDAtto,
                        persona.Gruppo.id_gruppo, sub_em);

                if (sub_em)
                {
                    var ref_em = await GetEM_DTO(em_riferimentoUId.Value, atto, persona);
                    emendamento.SubProgressivo = progressivo;
                    emendamento.Rif_UIDEM = em_riferimentoUId;
                    emendamento.IDStato = (int)StatiEnum.Bozza;
                    emendamento.IDTipo_EM = ref_em.IDTipo_EM;
                    emendamento.IDParte = ref_em.IDParte;
                    switch ((PartiEMEnum)emendamento.IDParte)
                    {
                        case PartiEMEnum.Titolo_PDL:
                            break;
                        case PartiEMEnum.Titolo:
                            emendamento.NTitolo = ref_em.NTitolo;
                            break;
                        case PartiEMEnum.Capo:
                            emendamento.NCapo = ref_em.NCapo;
                            break;
                        case PartiEMEnum.Articolo:
                            if (ref_em.UIDArticolo.HasValue) emendamento.UIDArticolo = ref_em.UIDArticolo;

                            if (ref_em.UIDComma.HasValue) emendamento.UIDComma = ref_em.UIDComma;

                            if (ref_em.UIDLettera.HasValue) emendamento.UIDLettera = ref_em.UIDLettera;

                            break;
                        case PartiEMEnum.Missione:
                            if (ref_em.NMissione.HasValue) emendamento.NMissione = ref_em.NMissione;

                            if (ref_em.NTitoloB.HasValue) emendamento.NTitoloB = ref_em.NTitoloB;

                            if (ref_em.NProgramma.HasValue) emendamento.NProgramma = ref_em.NProgramma;

                            break;
                        case PartiEMEnum.Allegato_Tabella:
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }

                    emendamento.TestoEM_originale =
                        $"L' {ref_em.N_EM.Replace("EM", "emendamento")} - {ref_em.TestoEM_originale}<br><strong>è così modificato:</strong><br>";
                    emendamento.TestoREL_originale = ref_em.TestoREL_originale;
                    emendamento.N_EM = GetNomeEM(emendamento, ref_em);
                }
                else
                {
                    emendamento.Progressivo = progressivo;
                    if (persona.IsSegreteriaAssemblea
                        || persona.IsPresidente)
                    {
                        emendamento.IDStato = (int)StatiEnum.Bozza;
                    }
                    else
                    {
                        emendamento.IDStato = (int)StatiEnum.Bozza;
                        var info_gruppo = await _unitOfWork.Gruppi.GetJoinGruppoAdmin(persona.Gruppo.id_gruppo);
                        if (info_gruppo is { AbilitaEMPrivati: true })
                            emendamento.IDStato = (int)StatiEnum.Bozza_Riservata;
                    }

                    emendamento.N_EM = GetNomeEM(emendamento, null);
                }

                if (persona.IsConsigliereRegionale ||
                    persona.IsAssessore)
                {
                    emendamento.UIDPersonaProponente = persona.UID_persona;
                    emendamento.PersonaProponente = new PersonaLightDto
                    {
                        UID_persona = persona.UID_persona,
                        cognome = persona.cognome,
                        nome = persona.nome
                    };
                }
                else
                {
                    if (persona.IsSegreteriaAssemblea
                        || persona.IsPresidente)
                    {
                        result.ListaConsiglieri =
                            await _logicPersona.GetConsiglieri();
                        result.ListaAssessori = await _logicPersona
                            .GetAssessoriRiferimento();
                    }
                    else
                    {
                        if (isGiunta)
                            result.ListaGruppo = await _logicPersona
                                .GetAssessoriRiferimento();
                        else
                            result.ListaGruppo = await _logicPersona.GetConsiglieriGruppo(persona.Gruppo.id_gruppo);
                    }
                }

                emendamento.UIDPersonaCreazione = persona.UID_persona;
                emendamento.DataCreazione = DateTime.Now;
                emendamento.idRuoloCreazione = (int)persona.CurrentRole;
                if (!persona.IsSegreteriaAssemblea
                    && !persona.IsPresidente)
                    emendamento.id_gruppo = persona.Gruppo.id_gruppo;

                emendamento.UIDAtto = atto.UIDAtto;
                emendamento.ATTI = _mapper.Map<ATTI, AttiDto>(atto);

                result.ListaPartiEmendabili = await GetPartiEM();
                result.ListaTipiEmendamento = await GetTipiEM();
                result.ListaMissioni = await GetMissioni();
                result.ListaTitoli_Missioni = await GetTitoliMissioni();
                result.ListaArticoli = await GetArticoli(atto.UIDAtto);

                result.Emendamento = emendamento;
                result.Atto = _mapper.Map<ATTI, AttiDto>(atto);

                if (persona.IsSegreteriaAssemblea)
                    result.Emendamento.TestoEM_originale = AppSettingsConfiguration.TestoEMCartaceo;

                return result;
            }
            catch (Exception e)
            {
                Log.Error("Logic - ModelloNuovoEM", e);
                throw e;
            }
        }

        public async Task<EmendamentiFormModel> ModelloModificaEM(EM emInDb, PersonaDto persona)
        {
            try
            {
                var atto = await _unitOfWork.Atti.Get(emInDb.UIDAtto);
                var em = await GetEM_DTO(emInDb, atto, persona);
                var result = new EmendamentiFormModel { Emendamento = em, Atto = em.ATTI, CurrentUser = persona };
                if (persona.CurrentRole != RuoliIntEnum.Consigliere_Regionale &&
                    persona.CurrentRole != RuoliIntEnum.Assessore_Sottosegretario_Giunta)
                {
                    if (persona.IsSegreteriaAssemblea)
                    {
                        result.ListaConsiglieri =
                            (await _unitOfWork.Persone.GetConsiglieri(
                                await _unitOfWork.Legislature.Legislatura_Attiva()))
                            .Select(_mapper.Map<View_UTENTI, PersonaDto>);
                        result.ListaAssessori = (await _unitOfWork.Persone
                                .GetAssessoriRiferimento(await _unitOfWork.Legislature.Legislatura_Attiva()))
                            .Select(_mapper.Map<View_UTENTI, PersonaDto>);
                        result.ListaAreaPolitica = Utility.GetEnumList<AreaPoliticaIntEnum>();
                    }
                    else
                    {
                        result.ListaGruppo = (await _unitOfWork.Gruppi.GetConsiglieriGruppo(
                                await _unitOfWork.Legislature.Legislatura_Attiva(), persona.Gruppo.id_gruppo))
                            .Select(_mapper.Map<View_UTENTI, PersonaDto>);
                    }
                }

                result.ListaPartiEmendabili = await GetPartiEM();
                result.ListaTipiEmendamento = await GetTipiEM();
                result.ListaMissioni = await GetMissioni();
                result.ListaTitoli_Missioni = await GetTitoliMissioni();
                result.ListaArticoli = (await _unitOfWork
                        .Articoli
                        .GetArticoli(em.UIDAtto))
                    .Select(_mapper.Map<ARTICOLI, ArticoliDto>);

                if (string.IsNullOrEmpty(em.TestoEM_Modificabile)) em.TestoEM_Modificabile = em.TestoEM_originale;

                return result;
            }
            catch (Exception e)
            {
                Log.Error("Logic - ModelloModificaEM", e);
                throw e;
            }
        }

        public async Task<EM> NuovoEmendamento(EmendamentiDto emendamentoDto, PersonaDto persona)
        {
            try
            {
                // #1724 progressivo e id_gruppo vengono dal gruppo del proponente: senza, l'insert non parte
                if (persona == null)
                    throw new InvalidOperationException(
                        "Il proponente non risulta tra gli utenti di PEM: l'emendamento non è stato salvato. Contatta l'amministratore del sistema PEM.");
                if (persona.Gruppo == null)
                    throw new InvalidOperationException(
                        $"Il proponente {persona.DisplayName} non ha un gruppo politico in corso in anagrafica: l'emendamento non è stato salvato. Contatta l'amministratore del sistema PEM.");

                InputSanitizer.ValidateAndThrowIfDangerous(emendamentoDto.TestoEM_originale, "Testo emendamento");
                emendamentoDto.TestoEM_originale = emendamentoDto.TestoEM_originale;
                InputSanitizer.ValidateAndThrowIfDangerous(emendamentoDto.TestoREL_originale, "Relazione illustrativa");
                emendamentoDto.TestoREL_originale = emendamentoDto.TestoREL_originale;
                
                var progressivo =
                    await _unitOfWork.Emendamenti.GetProgressivo(emendamentoDto.UIDAtto,
                        persona.Gruppo.id_gruppo,
                        emendamentoDto.Rif_UIDEM.HasValue);
                if (emendamentoDto.Rif_UIDEM.HasValue)
                {
                    // #1459
                    var emRiferimento = await _unitOfWork.Emendamenti.Get(emendamentoDto.Rif_UIDEM.Value);
                    if (emRiferimento.UIDPersonaProponente.Equals(emendamentoDto.UIDPersonaProponente))
                    {
                        throw new Exception("Non è possibile sub-emendare un proprio emendamento.");
                    }
                    emendamentoDto.SubProgressivo = progressivo;
                }
                else
                    emendamentoDto.Progressivo = progressivo;

                var em = _mapper.Map<EmendamentiDto, EM>(emendamentoDto);
                em.N_EM = null;
                em.ATTI = null;
                em.UIDEM = Guid.NewGuid();
                em.UID_QRCode = Guid.NewGuid();
                em.Eliminato = false;
                em.DataCreazione = DateTime.Now;
                em.OrdinePresentazione = 0;
                em.id_gruppo = persona.Gruppo.id_gruppo;
                // #1622 - carta bianca: salva la scelta di nascondere il gruppo
                em.NascondiGruppo = emendamentoDto.NascondiGruppo;

                // #1675 - azzera i metadati non pertinenti alla parte scelta (come gia' avviene in modifica).
                // Va fatto prima dell'insert: EF valida le lunghezze e un capo residuo oltre i 5 caratteri
                // farebbe fallire il salvataggio prima della pulizia.
                PuliziaMetaDati(em);

                _unitOfWork.Emendamenti.Add(em);
                await _unitOfWork.CompleteAsync();

                if (emendamentoDto.DocAllegatoGenerico_Stream != null)
                {
                    var path = ByteArrayToFile(emendamentoDto.DocAllegatoGenerico_Stream);
                    em.PATH_AllegatoGenerico =
                        Path.Combine(AppSettingsConfiguration.PrefissoCompatibilitaDocumenti, path);
                }

                if (emendamentoDto.DocEffettiFinanziari_Stream != null)
                {
                    var path = ByteArrayToFile(emendamentoDto.DocEffettiFinanziari_Stream);
                    em.PATH_AllegatoTecnico =
                        Path.Combine(AppSettingsConfiguration.PrefissoCompatibilitaDocumenti, path);
                }

                if (em.EffettiFinanziari == 0) em.PATH_AllegatoTecnico = string.Empty;

                if (em.UIDLettera.HasValue && string.IsNullOrEmpty(em.NLettera))
                {
                    var lettera = await _unitOfWork.Lettere.GetLettera(em.UIDLettera.Value);
                    em.NLettera = lettera.Lettera;
                }

                await _unitOfWork.CompleteAsync();

                //Controllo Tags
                if (!string.IsNullOrEmpty(em.Tags))
                {
                    var tags = JsonConvert.DeserializeObject<List<TagDto>>(em.Tags);
                    foreach (var t in tags)
                    {
                        var exists = await _unitOfWork.Emendamenti.TagExists(t.tag);
                        if (!exists)
                        {
                            _unitOfWork.Emendamenti.AddTag(t.tag);
                            await _unitOfWork.CompleteAsync();
                        }
                    }
                }

                return em;
            }
            catch (Exception e)
            {
                Log.Error("Logic - NuovoEmendamento", e);
                throw e;
            }
        }

        public async Task ModificaEmendamento(EmendamentiDto model, EM em, PersonaDto persona)
        {
            try
            {
                // #1724 l'API passa CurrentUser, che arriva null se la sua lettura fallisce: ci si ferma prima di toccare l'EM
                if (persona == null)
                    throw new InvalidOperationException(
                        "Dati dell'utente collegato non disponibili: l'emendamento non è stato modificato. Contatta l'amministratore del sistema PEM.");

                // #1577
                if (model.UIDPersonaProponente == Guid.Empty
                    || model.UIDPersonaProponente == null)
                {
                    throw new InvalidOperationException("Indicare il proponente");
                }
                if (model.IDStato != (int)StatiEnum.Bozza
                    && model.IDStato != (int)StatiEnum.Bozza_Riservata)
                    throw new InvalidOperationException($"Stato non valido [{model.IDStato}]");

                var updateDto = _mapper.Map<EmendamentiDto, EmendamentoLightDto>(model);
                _mapper.Map(updateDto, em);

                em.Tags = model.Tags;

                // #1622 - carta bianca: il flag non transita dal light dto, va assegnato a parte
                em.NascondiGruppo = model.NascondiGruppo;

                if (em.IDStato < (int)StatiEnum.Depositato)
                {
                    em.UIDPersonaModifica = persona.UID_persona;
                    em.DataModifica = DateTime.Now;
                }

                if (model.DocAllegatoGenerico_Stream != null)
                {
                    var path = ByteArrayToFile(model.DocAllegatoGenerico_Stream);
                    em.PATH_AllegatoGenerico =
                        Path.Combine(AppSettingsConfiguration.PrefissoCompatibilitaDocumenti, path);
                }

                if (model.DocEffettiFinanziari_Stream != null)
                {
                    var path = ByteArrayToFile(model.DocEffettiFinanziari_Stream);
                    em.PATH_AllegatoTecnico =
                        Path.Combine(AppSettingsConfiguration.PrefissoCompatibilitaDocumenti, path);
                }

                if (em.EffettiFinanziari == 0) em.PATH_AllegatoTecnico = string.Empty;

                if (em.UIDLettera.HasValue && string.IsNullOrEmpty(em.NLettera))
                {
                    var lettera = await _unitOfWork.Lettere.GetLettera(em.UIDLettera.Value);
                    em.NLettera = lettera.Lettera;
                }

                PuliziaMetaDati(em);

                await _unitOfWork.CompleteAsync();

                //Controllo Tags
                if (!string.IsNullOrEmpty(em.Tags))
                {
                    var tags = JsonConvert.DeserializeObject<List<TagDto>>(model.Tags);
                    foreach (var t in tags)
                    {
                        var exists = await _unitOfWork.Emendamenti.TagExists(t.tag);
                        if (!exists)
                        {
                            _unitOfWork.Emendamenti.AddTag(t.tag);
                            await _unitOfWork.CompleteAsync();
                        }
                    }
                }

                var firme = await _logicFirme.GetFirme(em, FirmeTipoEnum.ATTIVI);

                if (!string.IsNullOrEmpty(em.EM_Certificato))
                {
                    //re-crypt del testo certificato
                    var emDto = await GetEM_DTO(em);
                    emDto.EM_Certificato = string.Empty;
                    var body = await GetBodyEM(emDto,
                        firme.Where(item => item.UID_persona == em.UIDPersonaProponente).ToList(), persona,
                        TemplateTypeEnum.FIRMA);
                    var body_encrypt = CryptoHelper.EncryptString(body, BALHelper.Decrypt(em.Hash));

                    em.EM_Certificato = body_encrypt;
                    await _unitOfWork.CompleteAsync();
                    
                    // #1724 il testo modificato e' gia' salvato: le firme degli altri si tolgono anche se un
                    // firmatario non si trova piu', o resterebbero su un testo che non hanno firmato
                    var altreFirme = firme.Where(i => i.UID_persona != em.UIDPersonaProponente).ToList();
                    var firmatari = new List<string>();
                    foreach (var firma in altreFirme)
                    {
                        var firmatario = await _logicPersona.GetPersona(firma.UID_persona);
                        if (firmatario == null)
                        {
                            Log.Error($"ModificaEmendamento - firmatario {firma.UID_persona} non trovato: niente mail");
                            continue;
                        }

                        firmatari.Add(firmatario.email);
                    }
                    
                    if (firmatari.Count > 0)
                    {
                        try
                        {
                            var nome_em = emDto.N_EM;
                            var mailModel = new MailModel
                            {
                                DA = persona.email,
                                A = firmatari.Aggregate((i, j) => i + ";" + j),
                                OGGETTO =
                                    $"{nome_em} modificato dal consigliere proponente",
                                MESSAGGIO =
                                    $"{persona.DisplayName} ha modificato {nome_em}. <br> Pertanto il sistema ha invalidato tutte le firme apposte. <br> Contatta il proponente per firmare nuovamente l’atto. {GetBodyFooterMail()}"
                            };
                            await _logicUtil.InvioMail(mailModel);
                        }
                        catch (Exception e)
                        {
                            Log.Error("Invio mail", e);
                        }
                    }

                    if (altreFirme.Any())
                    {
                        await _logicFirme.RimuoviFirme(em);
                        await _unitOfWork.CompleteAsync();
                        await PreCompilaAreaPolitica(em);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("Logic - ModificaEmendamento", e);
                throw e;
            }
        }

        public async Task ModificaMetaDatiEmendamento(EmendamentiDto model, EM em, PersonaDto persona)
        {
            try
            {
                InputSanitizer.ValidateAndThrowIfDangerous(model.NOTE_EM, "Note riservate");
                model.NOTE_EM = model.NOTE_EM;
                InputSanitizer.ValidateAndThrowIfDangerous(model.NOTE_Griglia, "Note pubbliche");
                model.NOTE_Griglia = model.NOTE_Griglia;
                InputSanitizer.ValidateAndThrowIfDangerous(model.TestoEM_Modificabile, "Testo modificabile");
                model.TestoEM_Modificabile = model.TestoEM_Modificabile;
                
                var updateMetaDatiDto = _mapper.Map<EmendamentiDto, MetaDatiEMDto>(model);
                var emAggiornato = _mapper.Map(updateMetaDatiDto, em);
                
                emAggiornato.UIDPersonaModifica = persona.UID_persona;
                emAggiornato.DataModifica = DateTime.Now;
                if (!string.IsNullOrEmpty(model.TestoEM_Modificabile))
                {
                    emAggiornato.TestoEM_Modificabile = model.TestoEM_Modificabile;
                    emAggiornato.IDStato = (int)StatiEnum.Approvato_Con_Modifiche;
                }
                else if (string.IsNullOrEmpty(model.TestoEM_Modificabile) &&
                         !string.IsNullOrEmpty(em.TestoEM_Modificabile) &&
                         em.IDStato == (int)StatiEnum.Approvato_Con_Modifiche)
                {
                    //caso in cui l'utente voglia tornare allo stato precedente all' "approvato con modifiche"
                    emAggiornato.IDStato = (int)StatiEnum.Approvato;
                }

                if (em.UIDLettera.HasValue && string.IsNullOrEmpty(em.NLettera))
                {
                    var lettera = await _unitOfWork.Lettere.GetLettera(em.UIDLettera.Value);
                    em.NLettera = lettera.Lettera;
                }

                PuliziaMetaDati(em);

                await _unitOfWork.CompleteAsync();

                var atto = await _unitOfWork.Atti.Get(emAggiornato.UIDAtto);

                if (!atto.Fascicoli_Da_Aggiornare &&
                    (!string.IsNullOrEmpty(atto.LinkFascicoloPresentazione) ||
                     !string.IsNullOrEmpty(atto.LinkFascicoloVotazione)))
                    if (!string.IsNullOrEmpty(em.DataDeposito))
                    {
                        atto.Fascicoli_Da_Aggiornare = true;
                        await _unitOfWork.CompleteAsync();
                    }
                
                em.StampaValida = false;
                // #1722 per il job una stampa con Notifica e' un deposito: su una bozza partirebbe la mail "Depositato"
                if (!string.IsNullOrEmpty(em.DataDeposito))
                    _unitOfWork.Stampe.Add(new STAMPE
                    {
                        UIDStampa = Guid.NewGuid(),
                        UIDUtenteRichiesta = persona.UID_persona,
                        CurrentRole = (int)persona.CurrentRole,
                        DataRichiesta = DateTime.Now,
                        UIDAtto = em.UIDAtto,
                        Da = 1,
                        A = 1,
                        Ordine = 1,
                        Notifica = true,
                        Scadenza = DateTime.Now.AddDays(Convert.ToDouble(AppSettingsConfiguration.GiorniValiditaLink)),
                        UIDEM = em.UIDEM
                    });
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception e)
            {
                Log.Error("Logic - ModificaMetaDatiEmendamento", e);
                throw e;
            }
        }

        private void PuliziaMetaDati(EM em)
        {
            switch ((PartiEMEnum)em.IDParte)
            {
                case PartiEMEnum.Titolo_PDL:
                    CleanParteArticolo(em);
                    CleanParteMissione(em);
                    CleanParteTitolo(em);
                    CleanParteCapo(em);
                    break;
                case PartiEMEnum.Titolo:
                    CleanParteArticolo(em);
                    CleanParteMissione(em);
                    CleanParteCapo(em);
                    break;
                case PartiEMEnum.Capo:
                    CleanParteArticolo(em);
                    CleanParteMissione(em);
                    CleanParteTitolo(em);
                    break;
                case PartiEMEnum.Articolo:
                    CleanParteMissione(em);
                    CleanParteTitolo(em);
                    CleanParteCapo(em);
                    break;
                case PartiEMEnum.Missione:
                    CleanParteArticolo(em);
                    CleanParteTitolo(em);
                    CleanParteCapo(em);
                    break;
                default:
                    {
                        CleanParteArticolo(em);
                        CleanParteMissione(em);
                        CleanParteTitolo(em);
                        CleanParteCapo(em);
                        break;
                    }
            }

            if (em.IDStato != (int)StatiEnum.Approvato_Con_Modifiche) em.TestoEM_Modificabile = string.Empty;
        }

        private void CleanParteCapo(EM em)
        {
            em.NCapo = string.Empty;
        }

        private void CleanParteTitolo(EM em)
        {
            em.NTitolo = string.Empty;
        }

        private void CleanParteMissione(EM em)
        {
            em.NMissione = null;
            em.NProgramma = null;
            em.NTitoloB = null;
        }

        private void CleanParteArticolo(EM em)
        {
            em.UIDArticolo = null;
            em.UIDComma = null;
            em.NLettera = string.Empty;
            em.UIDLettera = null;
        }

        public async Task DeleteEmendamento(EM em, PersonaDto persona)
        {
            try
            {
                em.Eliminato = true;
                em.UIDPersonaModifica = persona.UID_persona;
                em.DataModifica = DateTime.Now;
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception e)
            {
                Log.Error("Logic - DeleteEmendamento", e);
                throw e;
            }
        }

        public async Task<IEnumerable<DestinatariNotificaDto>> GetInvitati(EM em)
        {
            try
            {
                var invitati = await _unitOfWork
                    .Emendamenti
                    .GetInvitati(em.UIDEM);
                var destinatari = invitati
                    .Select(_mapper.Map<NOTIFICHE_DESTINATARI, DestinatariNotificaDto>)
                    .ToList();
                var result = new List<DestinatariNotificaDto>();
                foreach (var destinatario in destinatari)
                {
                    destinatario.Firmato = await _unitOfWork
                        .Firme
                        .CheckFirmato(destinatario.NOTIFICHE.UIDEM, destinatario.UIDPersona);
                    result.Add(destinatario);
                }

                return result;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetInvitati", e);
                throw e;
            }
        }
        
        private string GetCssForTemplate(TemplateTypeEnum template)
        {
            switch (template)
            {
                case TemplateTypeEnum.PDF:
                    // CSS inline per PDF - zero richieste HTTP
                    return PdfCssProvider.GetInlineCss();
            
                case TemplateTypeEnum.MAIL:
                case TemplateTypeEnum.HTML:
                case TemplateTypeEnum.FIRMA:
                case TemplateTypeEnum.HTML_MODIFICABILE:
                default:
                    // Link esterni per browser
                    return "<link href=\"https://fonts.googleapis.com/icon?family=Material+Icons\" rel=\"stylesheet\">" +
                           "<link rel=\"stylesheet\" href=\"https://cdnjs.cloudflare.com/ajax/libs/materialize/1.0.0/css/materialize.min.css\">" +
                           $"<link rel=\"stylesheet\" href=\"{AppSettingsConfiguration.url_CLIENT}/content/site.css\">";
            }
        }

        public async Task<string> GetBodyEM(EmendamentiDto em, List<FirmeDto> firme, PersonaDto persona,
            TemplateTypeEnum template)
        {
            try
            {
                var atto = await _unitOfWork.Atti.Get(em.UIDAtto);
                var attoDto = _mapper.Map<ATTI, AttiDto>(atto);

                try
                {
                    var body = GetTemplate(template);
                    
                    // CSS diversi in base al template
                    body = GetCssForTemplate(template) + body;
                    
                    switch (template)
                    {
                        case TemplateTypeEnum.MAIL:
                        case TemplateTypeEnum.HTML:
                            GetBody(em, attoDto, firme, persona, false, ref body);
                            break;
                        case TemplateTypeEnum.PDF:
                            GetBody(em, attoDto, firme, persona, true, ref body);
                            break;
                        case TemplateTypeEnum.FIRMA:
                            GetBodyTemporaneo(em, attoDto, ref body);
                            break;
                        case TemplateTypeEnum.HTML_MODIFICABILE:
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(nameof(template), template, null);
                    }

                    return body;
                }
                catch (Exception e)
                {
                    Log.Error("GetBodyEM", e);
                    throw e;
                }
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetBodyEM", e);
                throw e;
            }
        }

        public async Task<string> GetCopertina(CopertinaModel model)
        {
            try
            {
                var countEM_Atto = await _unitOfWork.Atti.CountEM(model.Atto.UIDAtto, false, null, 0);
                var countSUBEM_Atto = await _unitOfWork.Atti.CountEM(model.Atto.UIDAtto, true, null, 0);

                var body = GetTemplate(TemplateTypeEnum.PDF_COPERTINA);
                body = body.Replace("{NumeroProgettoLegge}", model.Atto.NAtto);
                body = body.Replace("{OggettoProgettoLegge}", model.Atto.Oggetto);
                body = body.Replace("{DataOdierna}", DateTime.Now.ToString("dd/MM/yyyy"));

                if (countEM_Atto + countSUBEM_Atto != model.Totale)
                {
                    body = body.Replace("{CountEM}", $"EM/SUBEM estratti: {model.Totale}");
                    body = body.Replace("{CountSUBEM}", string.Empty);
                }
                else
                {
                    body = body.Replace("{CountEM}", $"EM: {countEM_Atto}");
                    body = body.Replace("{CountSUBEM}", $"/ SUBEM: {countSUBEM_Atto}");
                }

                body = body.Replace("{ORDINE}",
                    model.Ordinamento == OrdinamentoEnum.Votazione ? "VOTAZIONE" : "PRESENTAZIONE");

                return body;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetCopertina", e);
                throw e;
            }
        }

        public async Task<Dictionary<string, string>> Firma(ComandiAzioneModel firmaModel, PersonaDto persona,
            PinDto pin, bool firmaUfficio = false)
        {
            try
            {
                var results = new Dictionary<string, string>();
                var counterFirme = 1;
                var firstEM = await _unitOfWork.Emendamenti.Get(firmaModel.Lista.First(), false);
                var atto = await _unitOfWork.Atti.Get(firstEM.UIDAtto);

                var isRelatore = await _unitOfWork.Persone.IsRelatore(persona.UID_persona, firstEM.UIDAtto);
                var isAssessore = await _unitOfWork.Persone.IsAssessore(persona.UID_persona, firstEM.UIDAtto);

                var carica = await _unitOfWork.Persone.GetCarica(persona.UID_persona);

                foreach (var idGuid in firmaModel.Lista)
                {
                    if (counterFirme == Convert.ToInt32(AppSettingsConfiguration.LimiteFirmaMassivo) + 1) break;

                    var em = await GetEM(idGuid);
                    if (em == null)
                    {
                        results.Add(idGuid.ToString(), $"ERROR: Id [{idGuid}] NON TROVATO");
                        continue;
                    }

                    var emDto = await GetEM_DTO(em, atto, persona);
                    var n_em = emDto.N_EM;

                    if (em.IDStato > (int)StatiEnum.Depositato)
                    {
                        results.Add(idGuid.ToString(), $"ERROR: Emendamento {n_em} già votato e non è più sottoscrivibile.");
                        continue;
                    }

                    var firmaCert = string.Empty;

                    if (firmaUfficio)
                    {
                        //Controllo se l'utente ha già firmato
                        if (emDto.Firma_da_ufficio)
                        {
                            results.Add(idGuid.ToString(), $"ERROR: Emendamento {n_em} già firmato dall'ufficio.");
                            continue;
                        }

                        firmaCert = CryptoHelper.EncryptString($"{AppSettingsConfiguration.FirmaUfficio}"
                            , AppSettingsConfiguration.masterKey);
                    }
                    else
                    {
                        //Controllo se l'utente ha già firmato
                        if (emDto.Firmato_Da_Me) continue;

                        //Controllo la firma del proponente
                        if (!emDto.Firmato_Dal_Proponente && em.UIDPersonaProponente != persona.UID_persona)
                        {
                            results.Add(idGuid.ToString(), $"ERROR: Il Proponente non ha ancora firmato l'emendamento {n_em}.");
                            continue;
                        }

                        if (emDto.Firma_su_invito && em.UIDPersonaProponente != persona.UID_persona)
                        {
                            var check_notifica = await _unitOfWork.Notifiche_Destinatari.ExistDestinatarioNotifica(
                                emDto.UIDEM,
                                persona.UID_persona);

                            if (check_notifica == null)
                            {
                                results.Add(idGuid.ToString(),
                                    $"ERROR: Emendamento {n_em} non firmabile. Il proponente ha riservato la firma dell’emendamento a un gruppo ristretto.");
                                continue;
                            }
                        }

                        var info_codice_carica_gruppo = string.Empty;
                        switch (persona.CurrentRole)
                        {
                            case RuoliIntEnum.Consigliere_Regionale:
                                info_codice_carica_gruppo = persona.Gruppo.codice_gruppo;
                                break;
                            case RuoliIntEnum.Assessore_Sottosegretario_Giunta:
                                info_codice_carica_gruppo = carica;
                                break;
                        }

                        var bodyFirmaCert =
                            $"{persona.DisplayName} ({info_codice_carica_gruppo}){(isRelatore ? " - RELATORE" : string.Empty)}{(isAssessore ? " - Ass. capofila" : string.Empty)}";
                        firmaCert = CryptoHelper.EncryptString(bodyFirmaCert
                            , AppSettingsConfiguration.masterKey);
                    }

                    var dataFirma = CryptoHelper.EncryptString(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                        AppSettingsConfiguration.masterKey);

                    var countFirme = await _unitOfWork.Firme.CountFirme(idGuid);
                    if (countFirme == 0)
                    {
                        //Se è la prima firma dell'emendamento, questo viene cryptato e così certificato e non modificabile
                        em.Hash = firmaUfficio
                            ? CryptoHelper.EncryptString(AppSettingsConfiguration.MasterPIN,
                                AppSettingsConfiguration.masterKey)
                            : pin.PIN;
                        em.UIDPersonaPrimaFirma = persona.UID_persona;
                        em.DataPrimaFirma = DateTime.Now;
                        emDto.EM_Certificato = string.Empty;
                        var body = await GetBodyEM(emDto, new List<FirmeDto>
                            {
                                new FirmeDto
                                {
                                    UIDEM = idGuid,
                                    UID_persona = persona.UID_persona,
                                    FirmaCert = firmaCert,
                                    Data_firma = dataFirma,
                                    ufficio = firmaUfficio
                                }
                            }, persona,
                            TemplateTypeEnum.FIRMA);
                        var body_encrypt = CryptoHelper.EncryptString(body,
                            firmaUfficio ? AppSettingsConfiguration.MasterPIN : pin.PIN_Decrypt);

                        em.EM_Certificato = body_encrypt;
                    }

                    int tipoAreaFirma;
                    if (!firmaUfficio)
                        tipoAreaFirma = await _unitOfWork.Gruppi.GetTipoArea(persona.Gruppo.id_gruppo);
                    else
                        tipoAreaFirma = await _unitOfWork.Gruppi.GetTipoArea(em.id_gruppo);

                    await _unitOfWork.Firme.Firma(idGuid, persona.UID_persona, firmaCert, dataFirma, tipoAreaFirma,
                        firmaUfficio);

                    var destinatario_notifica =
                        await _unitOfWork.Notifiche_Destinatari.ExistDestinatarioNotifica(idGuid, persona.UID_persona);
                    if (destinatario_notifica != null)
                        await _unitOfWork.Notifiche_Destinatari.SetSeen_DestinatarioNotifica(destinatario_notifica,
                            persona.UID_persona);

                    results.Add(idGuid.ToString(), $"{n_em} - OK");
                    counterFirme++;

                    await PreCompilaAreaPolitica(em);

                    if (!atto.Fascicoli_Da_Aggiornare &&
                        (!string.IsNullOrEmpty(atto.LinkFascicoloPresentazione) ||
                         !string.IsNullOrEmpty(atto.LinkFascicoloVotazione)))
                        if (!string.IsNullOrEmpty(em.DataDeposito))
                        {
                            atto.Fascicoli_Da_Aggiornare = true;
                            await _unitOfWork.CompleteAsync();
                        }

                    if (em.IDStato >= (int)StatiEnum.Depositato)
                    {
                        em.StampaValida = false;
                        _unitOfWork.Stampe.Add(new STAMPE
                        {
                            UIDStampa = Guid.NewGuid(),
                            UIDUtenteRichiesta = persona.UID_persona,
                            CurrentRole = (int)persona.CurrentRole,
                            DataRichiesta = DateTime.Now,
                            UIDAtto = em.UIDAtto,
                            Da = 1,
                            A = 1,
                            Ordine = 1,
                            Notifica = true,
                            Scadenza = DateTime.Now.AddDays(Convert.ToDouble(AppSettingsConfiguration.GiorniValiditaLink)),
                            UIDEM = em.UIDEM
                        });
                        await _unitOfWork.CompleteAsync();
                    }
                }

                return results;
            }
            catch (Exception e)
            {
                Log.Error("Logic - FirmaEmendamento", e);
                throw e;
            }
        }

        private async Task PreCompilaAreaPolitica(EM em)
        {
            try
            {
                var firme = await _unitOfWork.Firme.GetFirmatari(em, FirmeTipoEnum.PRIMA_DEPOSITO);
                if (!firme.Any())
                    return;

                var firme_misto = firme.Count(f => f.id_AreaPolitica == (int)AreaPoliticaIntEnum.Misto);
                var firme_maggioranza = firme.Count(f => f.id_AreaPolitica == (int)AreaPoliticaIntEnum.Maggioranza);
                var firme_minoranza = firme.Count(f => f.id_AreaPolitica == (int)AreaPoliticaIntEnum.Minoranza);

                if (firme_maggioranza > 0 && firme_misto == 0)
                    em.AreaPolitica = (int)AreaPoliticaIntEnum.Maggioranza;
                else if (firme_minoranza > 0 && firme_misto == 0)
                    em.AreaPolitica = (int)AreaPoliticaIntEnum.Minoranza;
                else if (firme_maggioranza > 0 && firme_misto > 0)
                    em.AreaPolitica = (int)AreaPoliticaIntEnum.Misto_Maggioranza;
                else if (firme_minoranza > 0 && firme_misto > 0)
                    em.AreaPolitica = (int)AreaPoliticaIntEnum.Misto_Minoranza;

                await _unitOfWork.CompleteAsync();
            }
            catch (Exception)
            {
                // ignored
            }
        }

        public async Task<Dictionary<string, string>> RitiroFirmaEmendamento(ComandiAzioneModel firmaModel,
            PersonaDto persona)
        {
            try
            {
                var results = new Dictionary<string, string>();

                var firstEM = await _unitOfWork.Emendamenti.Get(firmaModel.Lista.First(), false);
                var atto = await _unitOfWork.Atti.Get(firstEM.UIDAtto);
                var seduta = await _unitOfWork.Sedute.Get(atto.UIDSeduta!.Value);

                var ruoloSegreterie = await _unitOfWork.Ruoli.Get((int)RuoliIntEnum.Segreteria_Assemblea);
                var jumpMail = false;

                foreach (var idGuid in firmaModel.Lista)
                {
                    var em = await GetEM(idGuid);
                    if (em == null)
                    {
                        results.Add("", $"ERROR: Id [{idGuid}] NON TROVATO");
                        continue;
                    }

                    var emDto = await GetEM_DTO(em, atto, persona);
                    var n_em = emDto.N_EM;

                    var countFirme = await _unitOfWork.Firme.CountFirme(idGuid);
                    if (countFirme == 1)
                    {
                        if (DateTime.Now > seduta.Data_seduta)
                        {
                            results.Add(n_em,
                                "ERROR: Non è possibile ritirare l'ultima firma, in quanto equivale al ritiro dell'emendamento: annuncia in Aula l'intenzione di ritiro della firma");
                            continue;
                        }

                        //RITIRA EM
                        em.IDStato = (int)StatiEnum.Ritirato;
                        em.UIDPersonaRitiro = persona.UID_persona;
                        em.DataRitiro = DateTime.Now;

                        if (DateTime.Now > seduta.Scadenza_presentazione.Value && DateTime.Now < seduta.Data_seduta)
                        {
                            jumpMail = true;
                            await _logicUtil.InvioMail(new MailModel
                            {
                                DA = "pem@consiglio.regione.lombardia.it",
                                A =
                                    $"{ruoloSegreterie.ADGroup.Replace(@"CONSIGLIO\", string.Empty)}@consiglio.regione.lombardia.it",
                                OGGETTO =
                                    $"[RITIRATO] {n_em} del {Utility.GetText_Tipo(atto.IDTipoAtto)} {atto.NAtto}",
                                MESSAGGIO =
                                    $"Il consigliere {persona.DisplayName_GruppoCode} ha ritirato l'ultima firma presente sull'emendamento. L'EMENDAMENTO E' QUINDI DA CONSIDERARSI RITIRATO."
                            });
                        }
                    }

                    //RITIRA FIRMA
                    var firmeAttive = await _unitOfWork
                        .Firme
                        .GetFirmatari(em, FirmeTipoEnum.ATTIVI);
                    FIRME firma_utente;
                    if (persona.IsSegreteriaAssemblea)
                        firma_utente = firmeAttive.Single(f => f.ufficio);
                    else
                        firma_utente = firmeAttive.Single(f => f.UID_persona == persona.UID_persona);

                    firma_utente.Data_ritirofirma =
                        CryptoHelper.EncryptString(DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                            AppSettingsConfiguration.masterKey);

                    if (DateTime.Now > seduta.Scadenza_presentazione.Value)
                        if (!jumpMail)
                            await _logicUtil.InvioMail(new MailModel
                            {
                                DA = "pem@consiglio.regione.lombardia.it",
                                A =
                                    $"{ruoloSegreterie.ADGroup.Replace(@"CONSIGLIO\", string.Empty)}@consiglio.regione.lombardia.it",
                                OGGETTO =
                                    $"[FIRMA-RITIRATA] {n_em} nel {Utility.GetText_Tipo(atto.IDTipoAtto)} {atto.NAtto}",
                                MESSAGGIO =
                                    $"Il consigliere {persona.DisplayName_GruppoCode} ha ritirato la propria firma dall'emendamento in oggetto"
                            });

                    em.StampaValida = false;
                    _unitOfWork.Stampe.Add(new STAMPE
                    {
                        UIDStampa = Guid.NewGuid(),
                        UIDUtenteRichiesta = persona.UID_persona,
                        CurrentRole = (int)persona.CurrentRole,
                        DataRichiesta = DateTime.Now,
                        UIDAtto = em.UIDAtto,
                        Da = 1,
                        A = 1,
                        Ordine = 1,
                        Notifica = true,
                        Scadenza = DateTime.Now.AddDays(Convert.ToDouble(AppSettingsConfiguration.GiorniValiditaLink)),
                        UIDEM = idGuid
                    });
                    await _unitOfWork.CompleteAsync();
                    
                    results.Add(n_em, "OK");
                    jumpMail = false;
                }

                return results;
            }
            catch (Exception e)
            {
                Log.Error("Logic - RitiroFirmaEmendamento", e);
                throw e;
            }
        }

        public async Task<Dictionary<Guid, string>> EliminaFirmaEmendamento(ComandiAzioneModel firmaModel,
            PersonaDto persona)
        {
            try
            {
                var results = new Dictionary<Guid, string>();
                var emendamenti = new List<EM>();

                foreach (var idGuid in firmaModel.Lista)
                {
                    var em = await GetEM(idGuid);
                    if (em == null)
                    {
                        results.Add(idGuid, "ERROR: NON TROVATO");
                        continue;
                    }

                    var countFirme = await _unitOfWork.Firme.CountFirme(idGuid);
                    if (countFirme == 1)
                    {
                        em.EM_Certificato = string.Empty;
                        em.DataPrimaFirma = null;
                        em.UIDPersonaPrimaFirma = null;
                    }

                    //RITIRA FIRMA
                    var firmeAttive = await _logicFirme.GetFirme(em, FirmeTipoEnum.ATTIVI);
                    var firma_utente = firmeAttive.Single(f => f.UID_persona == persona.UID_persona);
                    var firma_da_ritirare = await _unitOfWork.Firme.Get(firma_utente.UIDEM, firma_utente.UID_persona);
                    _unitOfWork.Firme.Remove(firma_da_ritirare);

                    emendamenti.Add(em);
                    results.Add(idGuid, "OK");
                }

                await _unitOfWork.CompleteAsync();

                // #1715 il ricalcolo legge le firme dal DB: va fatto dopo aver salvato le cancellazioni
                foreach (var em in emendamenti)
                    await PreCompilaAreaPolitica(em);

                return results;
            }
            catch (Exception e)
            {
                Log.Error("Logic - EliminaFirmaEmendamento", e);
                throw e;
            }
        }

        public async Task<Dictionary<Guid, string>> DepositaEmendamento(ComandiAzioneModel depositoModel,
            PersonaDto persona)
        {
            try
            {
                var results = new Dictionary<Guid, string>();

                var counterDepositi = 1;
                var firstEM = await _unitOfWork.Emendamenti.Get(depositoModel.Lista.First(), false);
                var atto = await _unitOfWork.Atti.Get(firstEM.UIDAtto);

                if (atto.BloccoEM)
                {
                    results.Add(Guid.NewGuid(), "ERROR: Blocco deposito attivo. Non puoi depositare altri emendamenti e/o subemendamenti.");
                    return results;
                }

                foreach (var idGuid in depositoModel.Lista)
                {
                    if (counterDepositi == Convert.ToInt32(AppSettingsConfiguration.LimiteDepositoMassivo) + 1) break;

                    var em = await GetEM(idGuid);
                    if (em == null)
                    {
                        results.Add(idGuid, "ERROR: NON TROVATO");
                        continue;
                    }

                    var emDto = await GetEM_DTO(em, atto, persona);
                    var n_em = emDto.N_EM;
                    if (emDto.IDStato >= (int)StatiEnum.Depositato) continue;

                    if (!emDto.Depositabile)
                    {
                        results.Add(idGuid, $"ERROR: Emendamento {n_em} non depositabile");
                        continue;
                    }

                    var etichetta_progressiva =
                        await _unitOfWork.Emendamenti.GetEtichetta(emDto.UIDAtto, emDto.Rif_UIDEM.HasValue) + 1;
                    var etichetta_encrypt =
                        CryptoHelper.EncryptString(etichetta_progressiva.ToString(), AppSettingsConfiguration.masterKey);

                    var checkProgressivo_unique =
                        await _unitOfWork.Emendamenti.CheckProgressivo(emDto.UIDAtto, etichetta_encrypt,
                            emDto.Rif_UIDEM.HasValue ? CounterEmendamentiEnum.SUB_EM : CounterEmendamentiEnum.EM);

                    if (!checkProgressivo_unique)
                    {
                        results.Add(idGuid, $"ERROR: Progressivo {n_em} occupato");
                        continue;
                    }

                    em.UIDPersonaDeposito = persona.UID_persona;
                    var ordine = await _unitOfWork.Emendamenti.GetOrdinePresentazione(emDto.UIDAtto) + 1;
                    em.OrdinePresentazione = em.OrdineVotazione = ordine;
                    em.Timestamp = DateTime.Now;
                    em.DataDeposito = CryptoHelper.EncryptString(em.Timestamp.Value.ToString("dd/MM/yyyy HH:mm:ss"),
                        AppSettingsConfiguration.masterKey);
                    em.IDStato = (int)StatiEnum.Depositato;
                    if (em.Rif_UIDEM.HasValue)
                        em.N_SUBEM = etichetta_encrypt;
                    else
                        em.N_EM = etichetta_encrypt;

                    var count_firme = await _unitOfWork.Firme.CountFirme(idGuid);
                    em.chkf = count_firme.ToString();
                    
                    results.Add(idGuid, $"{n_em} - OK");

                    _unitOfWork.Stampe.Add(new STAMPE
                    {
                        UIDStampa = Guid.NewGuid(),
                        UIDUtenteRichiesta = persona.UID_persona,
                        CurrentRole = (int)persona.CurrentRole,
                        DataRichiesta = DateTime.Now,
                        UIDAtto = em.UIDAtto,
                        Da = 1,
                        A = 1,
                        Ordine = 1,
                        Notifica = true,
                        Scadenza = DateTime.Now.AddDays(Convert.ToDouble(AppSettingsConfiguration.GiorniValiditaLink)),
                        UIDEM = idGuid
                    });
                    await _unitOfWork.CompleteAsync();

                    // #1715 l'area politica conta le firme presenti al deposito, qualunque flusso le abbia cambiate prima
                    await PreCompilaAreaPolitica(em);

                    // #1499
                    if (em.Rif_UIDEM.HasValue)
                    {
                        var padreEM = await GetEM(em.Rif_UIDEM.Value);
                        await SPOSTA_EM_TRATTAZIONE(em.UIDEM, padreEM.OrdineVotazione);
                    }

                    counterDepositi++;
                }

                return results;
            }
            catch (Exception e)
            {
                Log.Error("Logic - DepositaEmendamento", e);
                throw e;
            }
        }

        public async Task RitiraEmendamento(EM em, PersonaDto persona)
        {
            try
            {
                em.IDStato = (int)StatiEnum.Ritirato;
                em.UIDPersonaRitiro = persona.UID_persona;
                em.DataRitiro = DateTime.Now;

                if (DateTime.Now > em.ATTI.SEDUTE.Scadenza_presentazione &&
                    DateTime.Now < em.ATTI.SEDUTE.Data_seduta)
                {
                    // INVIO MAIL A SEGRETERIA PER AVVISARE DEL RITIRO DELL'EM DOPO IL TERMINE DELL'ATTO
                    var nome_em = GetNomeEM(em, em.Rif_UIDEM.HasValue ? await GetEM(em.Rif_UIDEM.Value) : null);
                    var ruoloSegreterie = await _unitOfWork.Ruoli.Get((int)RuoliIntEnum.Segreteria_Assemblea);
                    await _logicUtil.InvioMail(new MailModel
                    {
                        DA = AppSettingsConfiguration.EmailFrom,
                        A =
                            $"{ruoloSegreterie.ADGroup.Replace(@"CONSIGLIO\", string.Empty)}@consiglio.regione.lombardia.it",
                        OGGETTO = $"Ritirato {nome_em} nel {em.ATTI.TIPI_ATTO.Tipo_Atto} {em.ATTI.NAtto}",
                        MESSAGGIO = "ATTENZIONE: E' stato appena ritirato l'emendamento in oggetto"
                    });
                }
                else if (DateTime.Now > em.ATTI.SEDUTE.Data_seduta)
                {
                    throw new Exception(
                        "Non è possibile ritirare l'emendamento durante lo svolgimento della seduta: annuncia in Aula l'intenzione di ritiro");
                }
                
                em.StampaValida = false;
                _unitOfWork.Stampe.Add(new STAMPE
                {
                    UIDStampa = Guid.NewGuid(),
                    UIDUtenteRichiesta = persona.UID_persona,
                    CurrentRole = (int)persona.CurrentRole,
                    DataRichiesta = DateTime.Now,
                    UIDAtto = em.UIDAtto,
                    Da = 1,
                    A = 1,
                    Ordine = 1,
                    Notifica = true,
                    Scadenza = DateTime.Now.AddDays(Convert.ToDouble(AppSettingsConfiguration.GiorniValiditaLink)),
                    UIDEM = em.UIDEM
                });
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception e)
            {
                Log.Error("Logic - RitiraEmendamento", e);
                throw e;
            }
        }

        public async Task<Dictionary<Guid, string>> ModificaStatoEmendamento(ModificaStatoModel model, PersonaDto persona)
        {
            var results = new Dictionary<Guid, string>();

            if (model.Lista == null || !model.Lista.Any())
                return results;

            // #1678: il grafo collegato (articolo, comma, lettera, parte, stato, tipo) serve solo al
            // ramo OpenData. Sulle modifiche massive si carica la sola entita' EM, altrimenti ogni
            // emendamento trascina in memoria una manciata di entita' che poi il change tracker
            // ricontrolla a ogni salvataggio.
            var openDataAbilitato = AppSettingsConfiguration.AbilitaOpenData == "1"
                                    && StatiOpenData.Contains(model.Stato);

            ATTI atto = null;
            foreach (var idGuid in model.Lista)
            {
                var em = await _unitOfWork.Emendamenti.Get(idGuid, openDataAbilitato);
                if (em == null)
                {
                    results.Add(idGuid, "ERROR: NON TROVATO");
                    continue;
                }

                if (string.IsNullOrEmpty(em.DataDeposito))
                {
                    results.Add(idGuid, "SALTATO: NON DEPOSITATO");
                    continue;
                }

                if (atto == null)
                    atto = await _unitOfWork.Atti.Get(em.UIDAtto);

                em.IDStato = (int)model.Stato;
                em.StampaValida = false;

                if (!atto.Fascicoli_Da_Aggiornare &&
                    (!string.IsNullOrEmpty(atto.LinkFascicoloPresentazione) ||
                     !string.IsNullOrEmpty(atto.LinkFascicoloVotazione)))
                    atto.Fascicoli_Da_Aggiornare = true;

                _unitOfWork.Stampe.Add(new STAMPE
                {
                    UIDStampa = Guid.NewGuid(),
                    UIDUtenteRichiesta = persona.UID_persona,
                    CurrentRole = (int)persona.CurrentRole,
                    DataRichiesta = DateTime.Now,
                    UIDAtto = em.UIDAtto,
                    Da = 1,
                    A = 1,
                    Ordine = 1,
                    Notifica = true,
                    Scadenza = DateTime.Now.AddDays(Convert.ToDouble(AppSettingsConfiguration.GiorniValiditaLink)),
                    UIDEM = em.UIDEM
                });

                // Un solo salvataggio per emendamento: il trigger di audit duplica l'intera riga EM
                // a ogni UPDATE, quindi i salvataggi intermedi si pagano due volte.
                await _unitOfWork.CompleteAsync();
                results.Add(idGuid, "OK");

                try
                {
                    //OPENDATA
                    if (openDataAbilitato)
                    {
                        var wsOD = new UpsertOpenData();
                        var firme = await _logicFirme.GetFirme(em, FirmeTipoEnum.TUTTE);
                        var firmeDto = firme.ToList();
                        var emDto = await GetEM_DTO(em, atto, null, null, null, false);
                        var resultOpenData = await GetEM_OPENDATA(emDto, atto,
                            firmeDto,
                            await LeggiUtente(em.UIDPersonaProponente));
                        wsOD.UpsertEM(resultOpenData, AppSettingsConfiguration.OpenData_PrivateToken);
                    }
                }
                catch (Exception)
                {
                    // ignored
                }
            }

            return results;
        }

        /// <summary>
        ///     Ritorna la lista delle parti testo emendabili
        /// </summary>
        /// <returns></returns>
        public async Task<IEnumerable<PartiTestoDto>> GetPartiEM()
        {
            return (await _unitOfWork.Emendamenti.GetPartiEmendabili()).Select(_mapper.Map<PARTI_TESTO, PartiTestoDto>);
        }

        /// <summary>
        ///     Ritorna la lista dei tipi di emendamento disponibili
        /// </summary>
        /// <returns></returns>
        public async Task<IEnumerable<Tipi_EmendamentiDto>> GetTipiEM()
        {
            return (await _unitOfWork
                    .Emendamenti
                    .GetTipiEmendamento())
                .Select(_mapper.Map<TIPI_EM, Tipi_EmendamentiDto>);
        }

        /// <summary>
        ///     Ritorna la lista delle missioni nel db
        /// </summary>
        /// <returns></returns>
        public async Task<IEnumerable<MissioniDto>> GetMissioni()
        {
            return (await _unitOfWork
                    .Emendamenti
                    .GetMissioniEmendamento())
                .Select(_mapper.Map<MISSIONI, MissioniDto>);
        }

        /// <summary>
        ///     Ritorna la lista dei titoli missioni nel db
        /// </summary>
        /// <returns></returns>
        public async Task<IEnumerable<TitoloMissioniDto>> GetTitoliMissioni()
        {
            return (await _unitOfWork
                    .Emendamenti
                    .GetTitoliMissioneEmendamento())
                .Select(_mapper.Map<TITOLI_MISSIONI, TitoloMissioniDto>);
        }

        /// <summary>
        ///     Ritorna la lista degli stati disponibili nel db
        /// </summary>
        /// <returns></returns>
        public async Task<IEnumerable<StatiDto>> GetStatiEM()
        {
            return (await _unitOfWork
                    .Emendamenti
                    .GetStatiEmendamento())
                .Select(_mapper.Map<STATI_EM, StatiDto>);
        }

        /// <summary>
        ///     Ritorna la lista degli articoli emendabili disponibili per l'atto selezionato
        /// </summary>
        /// <param name="atto"></param>
        /// <returns></returns>
        public async Task<IEnumerable<ArticoliDto>> GetArticoli(Guid atto)
        {
            return (await _unitOfWork
                    .Articoli
                    .GetArticoli(atto))
                .Select(_mapper.Map<ARTICOLI, ArticoliDto>);
        }

        public async Task EliminaEmendamento(EM em, PersonaDto currentUser)
        {
            // #1572 / #1607 — il check va fatto sullo stato (BOZZA / BOZZA_RISERVATA),
            // non su Timestamp: per i cartacei Timestamp può risultare valorizzato
            // anche con l'EM ancora in bozza.
            if (em.IDStato != (int)StatiEnum.Bozza
                && em.IDStato != (int)StatiEnum.Bozza_Riservata)
            {
                throw new InvalidOperationException("Non è possibile eliminare un emendamento/subemendamento già depositato.");
            }
            
            em.Eliminato = true;
            em.DataElimina = DateTime.Now;
            em.UIDPersonaElimina = currentUser.UID_persona;

            em.UIDPersonaModifica = currentUser.UID_persona;
            em.DataModifica = em.DataElimina;

            await _unitOfWork.CompleteAsync();

            // #1490 Avviso ai firmatari che l'emendamento verrà eliminato

            var firme = await _logicFirme.GetFirme(em, FirmeTipoEnum.TUTTE);

            var firmatari = new List<string>();
            foreach (var firma in firme.Where(i => i.UID_persona != em.UIDPersonaProponente))
            {
                var firmatario = await _logicPersona.GetPersona(firma.UID_persona);
                firmatari.Add(firmatario.email);
            }

            if (firmatari.Count > 0)
            {
                try
                {
                    EM rifEM = null;
                    if (em.Rif_UIDEM.HasValue)
                    {
                        rifEM = await GetEM(em.Rif_UIDEM.Value);
                    }

                    var nome_em = GetNomeEM(em, rifEM);
                    var mailModel = new MailModel
                    {
                        DA = currentUser.email,
                        A = firmatari.Aggregate((i, j) => i + ";" + j),
                        OGGETTO =
                            $"L’emendamento {nome_em}, che hai sottoscritto è stato definitivamente eliminato.",
                        MESSAGGIO =
                            $"{currentUser.DisplayName_GruppoCode} ha eliminato l'emendamento {nome_em}. <br> Pertanto il sistema ha invalidato tutte le firme apposte. {GetBodyFooterMail()}"
                    };
                    await _logicUtil.InvioMail(mailModel);
                }
                catch (Exception e)
                {
                    Log.Error("Invio mail", e);
                }

                await _logicFirme.RimuoviFirme(em);
                await _unitOfWork.CompleteAsync();
            }
        }

        public async Task AssegnaNuovoProponente(EM em, AssegnaProponenteModel model)
        {
            var persona = await _logicPersona.GetPersona(model.NuovoProponente);
            persona.Gruppo = await _logicPersona
                .GetGruppoAttualePersona(model.NuovoProponente, model.IsAssessore);
            persona.CurrentRole = (!model.IsAssessore) ? RuoliIntEnum.Consigliere_Regionale : RuoliIntEnum.Assessore_Sottosegretario_Giunta;
            em.IDStato = (int)StatiEnum.Depositato;
            em.UIDPersonaProponenteOLD = em.UIDPersonaProponente;
            em.UIDPersonaProponente = model.NuovoProponente;
            em.id_gruppo = persona.Gruppo.id_gruppo;
            await _unitOfWork.CompleteAsync();
        }

        public async Task RaggruppaEmendamento(EM em, string colore)
        {
            em.Colore = colore;
            await _unitOfWork.CompleteAsync();
        }

        public async Task Proietta(EM em, Guid currentUId)
        {
            var em_in_proiezione = await _unitOfWork.Emendamenti.GetCurrentEMInProiezione(em.UIDAtto);
            if (em_in_proiezione != null) em_in_proiezione.Proietta = false;

            em.Proietta = true;
            em.DataProietta = DateTime.Now;
            em.UIDPersonaProietta = currentUId;
            await _unitOfWork.CompleteAsync();
        }

        public async Task<EM> GetEM(Guid id)
        {
            return await _unitOfWork.Emendamenti.Get(id);
        }

        public async Task<EM> GetEM(string id)
        {
            var guidId = new Guid(id);
            return await GetEM(guidId);
        }

        public async Task<EmendamentiDto> GetEM_DTO(Guid emendamentoUId, ATTI atto, PersonaDto persona,
            List<PersonaLightDto> relatori = null,
            PersonaDto presidente_regione = null, bool enable_cmd = true)
        {
            var em = await GetEM(emendamentoUId);
            return await GetEM_DTO(em, atto, persona, relatori, presidente_regione, enable_cmd);
        }
        
        public async Task<EmendamentiDto> GetEM_DTO_Word(Guid emendamentoUId)
        {
            var em = await GetEM(emendamentoUId);
            return await GetEM_DTO(em);
        }

        public async Task<EmendamentiDto> GetEM_DTO(Guid emendamentoUId)
        {
            var em = await GetEM(emendamentoUId);
            return await GetEM_DTO(em);
        }

        public async Task<EmendamentiDto> GetEM_DTO(EM em, ATTI atto, PersonaDto persona,
            List<PersonaLightDto> relatori = null, PersonaDto presidente_regione = null,
            bool enable_cmd = true)
        {
            try
            {
                em.ATTI = atto;

                var emendamentoDto = _mapper.Map<EM, EmendamentiDto>(em);

                emendamentoDto.N_EM = GetNomeEM(_mapper.Map<EM, EmendamentiDto>(em),
                    em.Rif_UIDEM.HasValue
                        ? await GetEM_DTO(em.Rif_UIDEM.Value, atto, persona)
                        : null);
                emendamentoDto.ConteggioFirme = await _logicFirme.CountFirme(emendamentoDto.UIDEM);
                if (!string.IsNullOrEmpty(emendamentoDto.DataDeposito))
                    emendamentoDto.DataDeposito = BALHelper.Decrypt(emendamentoDto.DataDeposito);

                if (!string.IsNullOrEmpty(emendamentoDto.EM_Certificato))
                    emendamentoDto.EM_Certificato = BALHelper.Decrypt(emendamentoDto.EM_Certificato, em.Hash);

                if (persona != null && (persona.CurrentRole == RuoliIntEnum.Consigliere_Regionale ||
                                        persona.CurrentRole == RuoliIntEnum.Assessore_Sottosegretario_Giunta))
                    emendamentoDto.Firmato_Da_Me = await _unitOfWork.Firme.CheckFirmato(em.UIDEM, persona.UID_persona);

                emendamentoDto.Firma_da_ufficio = await _unitOfWork.Firme.CheckFirmatoDaUfficio(emendamentoDto.UIDEM);
                if (emendamentoDto.Firma_da_ufficio)
                {
                    var firmaUfficio = await _logicFirme.GetFirmaUfficio(emendamentoDto);
                    emendamentoDto.Firma_ufficio = firmaUfficio;
                }

                emendamentoDto.Firmato_Dal_Proponente =
                    await _unitOfWork.Firme.CheckFirmato(em.UIDEM, em.UIDPersonaProponente);
                emendamentoDto.PersonaProponente = await LeggiUtente(em.UIDPersonaProponente);
                emendamentoDto.PersonaCreazione = await LeggiUtente(em.UIDPersonaCreazione);
                if (!string.IsNullOrEmpty(emendamentoDto.DataDeposito))
                    emendamentoDto.PersonaDeposito = await LeggiUtente(em.UIDPersonaDeposito);

                if (emendamentoDto.UIDPersonaModifica.HasValue)
                    emendamentoDto.PersonaModifica = await LeggiUtente(em.UIDPersonaModifica);

                var gruppo = await LeggiGruppo(em.id_gruppo);
                emendamentoDto.gruppi_politici = gruppo;

                if (persona == null) return emendamentoDto;

                emendamentoDto.AbilitaSUBEM = (emendamentoDto.IDStato == (int)StatiEnum.Depositato
                                               && emendamentoDto.UIDPersonaProponente != persona.UID_persona
                                               && !emendamentoDto.ATTI.Chiuso) ||
                                              (persona.CurrentRole == RuoliIntEnum.Amministratore_Giunta &&
                                               persona.IsSegreteriaAssemblea);

                if (persona.IsSegreteriaAssemblea_Vista)
                    if (emendamentoDto.ConteggioFirme > 1)
                    {
                        var firme = await _logicFirme.GetFirme(emendamentoDto, FirmeTipoEnum.ATTIVI);
                        emendamentoDto.Firme = firme
                            .Where(f => f.UID_persona != emendamentoDto.UIDPersonaProponente)
                            .Select(f => f.FirmaCert)
                            .Aggregate((i, j) => i + "<br>" + j);
                    }

                if (enable_cmd)
                {
                    if (string.IsNullOrEmpty(em.DataDeposito))
                        emendamentoDto.Depositabile = _unitOfWork
                            .Emendamenti
                            .CheckIfDepositabile(emendamentoDto,
                                persona);

                    if (em.IDStato <= (int)StatiEnum.Depositato)
                        emendamentoDto.Firmabile = await _unitOfWork
                            .Firme
                            .CheckIfFirmabile(emendamentoDto,
                                persona);

                    if (!em.DataRitiro.HasValue && em.IDStato == (int)StatiEnum.Depositato)
                        emendamentoDto.Ritirabile = _unitOfWork
                            .Emendamenti
                            .CheckIfRitirabile(emendamentoDto,
                                persona);

                    if (string.IsNullOrEmpty(em.DataDeposito))
                        emendamentoDto.Eliminabile = _unitOfWork
                            .Emendamenti
                            .CheckIfEliminabile(emendamentoDto,
                                persona);

                    emendamentoDto.Modificabile = _unitOfWork
                        .Emendamenti
                        .CheckIfModificabile(emendamentoDto,
                            persona);

                    emendamentoDto.Invito_Abilitato = _unitOfWork
                        .Notifiche
                        .CheckIfNotificabile(emendamentoDto,
                            persona);
                }

                if (relatori != null)
                    if (relatori.Any(r => r.UID_persona == emendamentoDto.UIDPersonaProponente))
                        emendamentoDto.Proponente_Relatore = true;

                if (atto.UIDAssessoreRiferimento.HasValue)
                    emendamentoDto.Proponente_Assessore_Riferimento =
                        emendamentoDto.UIDPersonaProponente == atto.UIDAssessoreRiferimento;

                var presentato_oltre_termini = false;
                if (presidente_regione != null)
                    presentato_oltre_termini = IsOutdate(emendamentoDto, presidente_regione);

                emendamentoDto.PresentatoOltreITermini = presentato_oltre_termini;
                return emendamentoDto;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEM_DTO", e);
                return null;
            }
        }

        private async Task<EmendamentiDto> GetEM_DTO(EM em)
        {
            try
            {
                var emendamentoDto = _mapper.Map<EM, EmendamentiDto>(em);

                emendamentoDto.N_EM = GetNomeEM(_mapper.Map<EM, EmendamentiDto>(em),
                    em.Rif_UIDEM.HasValue
                        ? await GetEM_DTO(em.Rif_UIDEM.Value)
                        : null);
                emendamentoDto.ConteggioFirme = await _logicFirme.CountFirme(emendamentoDto.UIDEM);
                
                if (!string.IsNullOrEmpty(emendamentoDto.DataDeposito))
                    emendamentoDto.DataDeposito = BALHelper.Decrypt(emendamentoDto.DataDeposito);

                if (!string.IsNullOrEmpty(emendamentoDto.EM_Certificato))
                    emendamentoDto.EM_Certificato = BALHelper.Decrypt(emendamentoDto.EM_Certificato, em.Hash);

                emendamentoDto.Firma_da_ufficio = await _unitOfWork.Firme.CheckFirmatoDaUfficio(emendamentoDto.UIDEM);
                if (emendamentoDto.Firma_da_ufficio)
                {
                    var firmaUfficio = await _logicFirme.GetFirmaUfficio(emendamentoDto);
                    emendamentoDto.Firma_ufficio = firmaUfficio;
                }

                emendamentoDto.Firmato_Dal_Proponente =
                    await _unitOfWork.Firme.CheckFirmato(em.UIDEM, em.UIDPersonaProponente);
                emendamentoDto.PersonaProponente = await LeggiUtente(em.UIDPersonaProponente);
                emendamentoDto.gruppi_politici = await LeggiGruppo(em.id_gruppo);

                return emendamentoDto;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEM_DTO", e);
                throw e;
            }
        }

        private bool IsOutdate(EmendamentiDto emendamentoDto, PersonaDto presidente_regione)
        {
            var result = false;
            if (emendamentoDto.IDStato >= (int)StatiEnum.Depositato)
                if (emendamentoDto.ATTI.SEDUTE.Scadenza_presentazione == null)
                    return result;
            if (emendamentoDto.Timestamp >
                emendamentoDto.ATTI.SEDUTE.Scadenza_presentazione)
            {
                result = true;

                if (emendamentoDto.IsSUBEM)
                    result = false;

                if (emendamentoDto.Proponente_Relatore || emendamentoDto.Proponente_Assessore_Riferimento)
                    result = false;

                if (emendamentoDto.Firmato_Dal_Proponente)
                    if (emendamentoDto.UIDPersonaProponente == presidente_regione.UID_persona)
                        result = false;

                if (emendamentoDto.Rif_UIDEM != null) result = false;
            }

            return result;
        }

        public async Task<EmendamentiDto> GetEM_DTO_Light(Guid uidEM, ATTI atto, PersonaDto persona)
        {
            try
            {
                var em = await _unitOfWork.Emendamenti.Get(uidEM);
                em.ATTI = atto;

                var emendamentoDto = _mapper.Map<EM, EmendamentiDto>(em);
                EmendamentiDto rifEM = null;
                if (em.Rif_UIDEM.HasValue) rifEM = await GetEM_DTO_Light(em.Rif_UIDEM.Value, atto, persona);

                emendamentoDto.N_EM = GetNomeEM(emendamentoDto, rifEM);

                if (!string.IsNullOrEmpty(emendamentoDto.DataDeposito))
                    emendamentoDto.DataDeposito = BALHelper.Decrypt(emendamentoDto.DataDeposito);

                emendamentoDto.PersonaProponente = await LeggiUtente(em.UIDPersonaProponente);

                return emendamentoDto;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEM_DTO", e);
                throw e;
            }
        }

        public async Task<EmendamentoExtraLightDto> GetEM_DTO_Light(Guid uidEM)
        {
            try
            {
                var em = await _unitOfWork.Emendamenti.Get(uidEM);
                var emendamentoDto = _mapper.Map<EM, EmendamentoExtraLightDto>(em);

                emendamentoDto.N_EM = GetNomeEM(_mapper.Map<EM, EmendamentiDto>(em),
                    em.Rif_UIDEM.HasValue
                        ? await GetEM_DTO(em.Rif_UIDEM.Value)
                        : null);

                if (!string.IsNullOrEmpty(emendamentoDto.DataDeposito))
                    emendamentoDto.DataDeposito = BALHelper.Decrypt(emendamentoDto.DataDeposito);

                var proponente = await _logicPersona.GetPersona(em.UIDPersonaProponente);

                emendamentoDto.PersonaProponente = _mapper.Map<PersonaDto, PersonaExtraLightDto>(proponente);

                var gruppo = await _unitOfWork.Gruppi.Get(em.id_gruppo);
                emendamentoDto.PersonaProponente.codice_gruppo = gruppo.codice_gruppo;

                return emendamentoDto;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEM_DTO", e);
                throw e;
            }
        }

        public async Task<EmendamentiViewModel> GetEmendamenti(BaseRequest<EmendamentiDto> model,
            PersonaDto persona, int CLIENT_MODE, int VIEW_MODE, PersonaDto presidente_regione, Uri uri, bool light_mode = false)
        {
            try
            {
                // Salva il filtro completo per la response;
                // CreateQueryExtendedRequestEM rimuovera' dal model.filtro gli statement promossi.
                var filterModel = model.filtro.ToList();

                var queryExtended = CreateQueryExtendedRequestEM(model, persona);

                var queryFilter = new Filter<EM>();
                queryFilter.ImportStatements(model.filtro);

                var em_in_db = await _unitOfWork
                    .Emendamenti
                    .GetAll(persona,
                        model.page,
                        model.size,
                        CLIENT_MODE,
                        model.ordine,
                        queryFilter,
                        queryExtended);

                if (!em_in_db.Any())
                    return new EmendamentiViewModel
                    {
                        Data = new BaseResponse<EmendamentiDto>(
                            model.page,
                            model.size,
                            new List<EmendamentiDto>(),
                            filterModel,
                            0,
                            uri),
                        Mode = (ClientModeEnum)Convert.ToInt16(CLIENT_MODE),
                        ViewMode = (ViewModeEnum)Convert.ToInt16(VIEW_MODE),
                        Ordinamento = model.ordine,
                        CurrentUser = persona
                    };

                var attoUid = queryExtended.UIDAtto ?? Guid.Empty;
                if (attoUid == Guid.Empty)
                {
                    var attoStmt = filterModel.FirstOrDefault(f =>
                        f.PropertyId == nameof(EmendamentiDto.UIDAtto));
                    if (attoStmt?.Value != null)
                        attoUid = new Guid(attoStmt.Value.ToString());
                }

                var atto = await _unitOfWork.Atti.Get(attoUid);
                var relatori = await _unitOfWork.Atti.GetRelatori(attoUid);

                var result = new List<EmendamentiDto>();
                // Se GetEM_DTO ritorna null (dati EF incongruenti, es. STATI_EM non risolto),
                // l'EM viene segnalato in EmendamentiSaltati con un'etichetta leggibile.
                var emendamentiSaltati = new List<string>();
                foreach (var em in em_in_db)
                {
                    EmendamentiDto dto;
                    if (light_mode)
                        dto = await GetEM_DTO_Light(em, atto, persona);
                    else
                        dto = await GetEM_DTO(em, atto, persona, relatori.ToList(), presidente_regione);

                    if (dto != null)
                    {
                        result.Add(dto);
                        continue;
                    }

                    // Etichetta dell'EM saltato: decifriamo N_EM/N_SUBEM per il numero "ufficiale"
                    // mostrato in griglia (Progressivo e' un contatore interno e non coincide).
                    // Include sulle navigazioni disattivato: serve a non far fallire la Get quando
                    // STATI_EM/TIPI_EM e' inconsistente (il caso che ha portato qui).
                    EM emEntity = null;
                    try { emEntity = await _unitOfWork.Emendamenti.Get(em, includes: false); }
                    catch { /* la entita' non e' recuperabile: fallback su UIDEM */ }

                    var etichetta = $"EM (uid {em})";
                    if (emEntity != null)
                    {
                        try
                        {
                            if (emEntity.Rif_UIDEM.HasValue)
                            {
                                if (!string.IsNullOrEmpty(emEntity.N_SUBEM))
                                    etichetta = "SUBEM " + CryptoHelper.DecryptString(
                                        emEntity.N_SUBEM, AppSettingsConfiguration.masterKey);
                                else if (emEntity.SubProgressivo.HasValue)
                                    etichetta = $"SUBEM TEMP {emEntity.SubProgressivo}";
                            }
                            else
                            {
                                if (!string.IsNullOrEmpty(emEntity.N_EM))
                                    etichetta = "EM " + CryptoHelper.DecryptString(
                                        emEntity.N_EM, AppSettingsConfiguration.masterKey);
                                else if (emEntity.Progressivo.HasValue)
                                    etichetta = $"EM TEMP {emEntity.Progressivo}";
                            }
                        }
                        catch
                        {
                            // Se la decifratura fallisce, ripieghiamo sul progressivo (sempre in chiaro).
                            if (emEntity.Rif_UIDEM.HasValue && emEntity.SubProgressivo.HasValue)
                                etichetta = $"SUBEM TEMP {emEntity.SubProgressivo}";
                            else if (emEntity.Progressivo.HasValue)
                                etichetta = $"EM TEMP {emEntity.Progressivo}";
                        }
                    }
                    emendamentiSaltati.Add(etichetta);
                }

                // Il count riusa queryExtended e queryFilter gia' preparati: gli statement promossi
                // sono stati rimossi da CreateQueryExtendedRequestEM.
                var total_em = await _unitOfWork.Emendamenti.Count(model.id, persona,
                    CounterEmendamentiEnum.NONE, CLIENT_MODE, queryFilter, queryExtended);

                var conteggiGruppi = new List<View_Conteggi_EM_Gruppi_Politici>();
                var conteggiAreePolitiche = new List<View_Conteggi_EM_Area_Politica>();

                if (persona.IsSegreteriaAssemblea_Vista || CLIENT_MODE == (int)ClientModeEnum.TRATTAZIONE)
                {
                    conteggiGruppi = await _unitOfWork.Emendamenti.GetConteggiGruppi(atto.UIDAtto);
                    conteggiAreePolitiche = await _unitOfWork.Emendamenti.GetConteggiAreePolitiche(atto.UIDAtto);
                }

                return new EmendamentiViewModel
                {
                    Data = new BaseResponse<EmendamentiDto>(
                        model.page,
                        model.size,
                        result,
                        filterModel,
                        total_em,
                        uri),
                    // Atto popolato anche nel ramo nuovo: i flussi di export/stampa lo richiedono
                    // per ricavare intestazione documento, fascicolo presentazione/votazione, ecc.
                    Atto = _mapper.Map<ATTI, AttiDto>(atto),
                    Mode = (ClientModeEnum)Convert.ToInt16(CLIENT_MODE),
                    ViewMode = (ViewModeEnum)Convert.ToInt16(VIEW_MODE),
                    Ordinamento = model.ordine,
                    ConteggiGruppi = conteggiGruppi
                        .Select(_mapper.Map<View_Conteggi_EM_Gruppi_Politici, View_Conteggi_EM_Gruppi_PoliticiDto>)
                        .ToList(),
                    ConteggiAreePolitiche = conteggiAreePolitiche
                        .Select(_mapper.Map<View_Conteggi_EM_Area_Politica, View_Conteggi_EM_Area_PoliticaDto>).ToList(),
                    EmendamentiSaltati = emendamentiSaltati,
                    CurrentUser = persona
                };
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEmendamenti", e);
                throw e;
            }
        }

        /// <summary>
        ///     #1626 - Ricerca trasversale degli emendamenti/subemendamenti (Area Aula). A differenza
        ///     di GetEmendamenti non e' vincolata a un singolo atto: applica i filtri (legislatura,
        ///     proponente, firmatario, gruppo, area politica, testo/oggetto, effetti finanziari,
        ///     EM/SUBEM) su tutto l'archivio dei depositati e per ogni emendamento popola l'atto
        ///     (PDL) e la seduta di riferimento, necessari alla griglia dei risultati.
        /// </summary>
        public async Task<EmendamentiViewModel> GetEmendamentiGlobale(BaseRequest<EmendamentiDto> model,
            PersonaDto persona, int VIEW_MODE, Uri uri)
        {
            try
            {
                var filterModel = model.filtro.ToList();

                // CreateQueryExtendedRequestEM rimuove dal model.filtro gli statement promossi/estratti.
                var queryExtended = CreateQueryExtendedRequestEM(model, persona);
                queryExtended.RicercaGlobale = true;

                var queryFilter = new Filter<EM>();
                queryFilter.ImportStatements(model.filtro);

                var em_in_db = await _unitOfWork
                    .Emendamenti
                    .GetAll(persona,
                        model.page,
                        model.size,
                        (int)ClientModeEnum.TRATTAZIONE,
                        model.ordine,
                        queryFilter,
                        queryExtended);

                if (!em_in_db.Any())
                    return new EmendamentiViewModel
                    {
                        Data = new BaseResponse<EmendamentiDto>(
                            model.page, model.size, new List<EmendamentiDto>(), filterModel, 0, uri),
                        Mode = ClientModeEnum.TRATTAZIONE,
                        ViewMode = (ViewModeEnum)Convert.ToInt16(VIEW_MODE),
                        Ordinamento = model.ordine,
                        CurrentUser = persona
                    };

                // Gli EM provengono da atti diversi: cache degli atti per evitare letture ripetute.
                var attiCache = new Dictionary<Guid, ATTI>();
                var result = new List<EmendamentiDto>();
                var emendamentiSaltati = new List<string>();

                foreach (var uid in em_in_db)
                {
                    var em = await GetEM(uid);
                    if (em == null)
                    {
                        emendamentiSaltati.Add($"EM (uid {uid})");
                        continue;
                    }

                    if (!attiCache.TryGetValue(em.UIDAtto, out var atto))
                    {
                        atto = await _unitOfWork.Atti.Get(em.UIDAtto);
                        attiCache[em.UIDAtto] = atto;
                    }

                    // Griglia di sola lettura: enable_cmd=false evita i controlli sui comandi per EM.
                    var dto = await GetEM_DTO(em, atto, persona, null, null, false);
                    if (dto != null)
                        result.Add(dto);
                    else
                        emendamentiSaltati.Add($"EM (uid {uid})");
                }

                var total_em = await _unitOfWork.Emendamenti.CountGlobale(persona, queryFilter, queryExtended);

                return new EmendamentiViewModel
                {
                    Data = new BaseResponse<EmendamentiDto>(
                        model.page, model.size, result, filterModel, total_em, uri),
                    Mode = ClientModeEnum.TRATTAZIONE,
                    ViewMode = (ViewModeEnum)Convert.ToInt16(VIEW_MODE),
                    Ordinamento = model.ordine,
                    EmendamentiSaltati = emendamentiSaltati,
                    CurrentUser = persona
                };
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEmendamentiGlobale", e);
                throw;
            }
        }

        /// <summary>
        ///     #1626 - Scarica tutti gli emendamenti che soddisfano i filtri della ricerca
        ///     trasversale (size = -1) per la generazione dei report cross-atto.
        /// </summary>
        public async Task<IEnumerable<EmendamentiDto>> ScaricaEmendamentiGlobale(EmendamentiViewModel model,
            PersonaDto persona)
        {
            var vm = await GetEmendamentiGlobale(new BaseRequest<EmendamentiDto>
            {
                ordine = model.Ordinamento,
                page = 1,
                size = -1,
                filtro = model.Data.Filters
            },
                persona,
                (int)model.ViewMode,
                new Uri(AppSettingsConfiguration.url_CLIENT));

            return vm.Data.Results;
        }

        public async Task<EmendamentiViewModel> GetEmendamentiWord(BaseRequest<EmendamentiDto> model,
            PersonaDto persona, int CLIENT_MODE, int VIEW_MODE, PersonaDto presidente_regione, int total_em)
        {
            try
            {
                var queryFilter = new Filter<EM>();
                var tags = new List<TagDto>();
                var firmatari = new List<Guid>();
                var proponenti = new List<Guid>();
                var gruppi = new List<int>();
                var stati = new List<int>();

                queryFilter.ImportStatements(model.filtro);

                var uidem_in_db = await _unitOfWork
                    .Emendamenti
                    .GetAll(persona,
                        model.ordine,
                        model.page,
                        model.size,
                        CLIENT_MODE,
                        queryFilter,
                        firmatari,
                        proponenti,
                        gruppi,
                        stati,
                        tags);

                if (!uidem_in_db.Any())
                    return new EmendamentiViewModel
                    {
                        Data = new BaseResponse<EmendamentiDto>(
                            model.page,
                            model.size,
                            new List<EmendamentiDto>(),
                            model.filtro,
                            0),
                        Mode = (ClientModeEnum)Convert.ToInt16(CLIENT_MODE),
                        ViewMode = (ViewModeEnum)Convert.ToInt16(VIEW_MODE),
                        Ordinamento = model.ordine,
                        CurrentUser = persona
                    };

                var result = new List<EmendamentiDto>();
                foreach (var uId in uidem_in_db)
                {
                    var dto = await GetEM_DTO_Word(uId);
                    result.Add(dto);
                }

                return new EmendamentiViewModel
                {
                    Data = new BaseResponse<EmendamentiDto>(
                        model.page,
                        model.size,
                        result,
                        model.filtro,
                        total_em),
                    Mode = (ClientModeEnum)Convert.ToInt16(CLIENT_MODE),
                    ViewMode = (ViewModeEnum)Convert.ToInt16(VIEW_MODE),
                    Ordinamento = model.ordine,
                    CurrentUser = persona
                };
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEmendamenti Word", e);
                throw e;
            }
        }
        
        public async Task<List<Guid>> GetEmendamentiSoloIds(BaseRequest<EmendamentiDto> model,
            PersonaDto persona, int CLIENT_MODE)
        {
            try
            {
                var queryExtended = CreateQueryExtendedRequestEM(model, persona);

                var queryFilter = new Filter<EM>();
                queryFilter.ImportStatements(model.filtro);

                var em_in_db = await _unitOfWork
                    .Emendamenti
                    .GetAll(persona,
                        model.page,
                        model.size,
                        CLIENT_MODE,
                        model.ordine,
                        queryFilter,
                        queryExtended);

                return em_in_db.ToList();
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEmendamentiSoloIds", e);
                throw e;
            }
        }

        public async Task<EmendamentiViewModel> GetEmendamenti_RawChunk(BaseRequest<EmendamentiDto> model,
            PersonaDto persona, int CLIENT_MODE, Uri uri,
            bool open_data_enabled = false, bool light_version = false)
        {
            try
            {
                var filterModel = model.filtro.ToList();

                var queryExtended = CreateQueryExtendedRequestEM(model, persona);

                var queryFilter = new Filter<EM>();
                queryFilter.ImportStatements(model.filtro);

                var em_in_db = await _unitOfWork
                    .Emendamenti
                    .GetAll(persona,
                        model.page,
                        -1,
                        CLIENT_MODE,
                        model.ordine,
                        queryFilter,
                        queryExtended);

                var result = new List<EmendamentiDto>();

                // #1730 gli export Excel non usano conteggi e controlli sulle firme: sono quattro query per EM,
                // e sul PDL 220 (11.400 EM) l'export non arrivava in fondo
                var atto = light_version ? await _unitOfWork.Atti.Get(model.id) : null;
                foreach (var guid in em_in_db)
                    try
                    {
                        var em = light_version
                            ? await GetEM_DTO_Light(guid, atto, persona)
                            : await GetEM_DTO(guid);

                        em.PersonaProponente = await LeggiUtente(em.UIDPersonaProponente);
                        em.gruppi_politici = await LeggiGruppo(em.id_gruppo);
                        result.Add(em);
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine(e);
                    }

                return new EmendamentiViewModel
                {
                    Data = new BaseResponse<EmendamentiDto>(
                        model.page,
                        model.size,
                        result,
                        filterModel,
                        em_in_db.Count(),
                        uri),
                    Mode = (ClientModeEnum)Convert.ToInt16(CLIENT_MODE),
                    CurrentUser = persona
                };
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEmendamenti_RawChunk", e);
                throw e;
            }
        }

        public async Task<List<EmendamentiDto>> GetEmendamenti_RichiestaPropriaFirma(BaseRequest<EmendamentiDto> model,
            PersonaDto persona, int CLIENT_MODE)
        {
            try
            {
                var em_in_db = await _unitOfWork
                    .Emendamenti
                    .GetAll_RichiestaPropriaFirma(model.id,
                        persona,
                        model.ordine,
                        model.page,
                        model.size,
                        CLIENT_MODE);
                var result = new List<EmendamentiDto>();
                if (em_in_db == null) return result;
                var emInDb = em_in_db.ToList();
                if (!emInDb.Any()) return result;

                var atto = await _unitOfWork.Atti.Get(emInDb.First().UIDAtto);

                foreach (var em in emInDb)
                {
                    var dto = await GetEM_DTO(em, atto, null);
                    result.Add(dto);
                }

                return result;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEmendamenti", e);
                throw e;
            }
        }

        public async Task<List<EmendamentiDto>> GetEmendamenti(ByQueryModel model)
        {
            try
            {
                var emendamenti = _unitOfWork
                    .Emendamenti
                    .GetAll(model);
                var result = new List<EmendamentiDto>();
                var atto = await _unitOfWork.Atti.Get(emendamenti.First().UIDAtto);
                foreach (var em in emendamenti)
                {
                    var dto = await GetEM_DTO(em, atto, null);
                    result.Add(dto);
                }

                return result;
            }
            catch (Exception e)
            {
                Log.Error("Logic - GetEmendamenti", e);
                throw e;
            }
        }

        public async Task<int> CountEM(BaseRequest<EmendamentiDto> model, PersonaDto persona, int CLIENT_MODE,
            CounterEmendamentiEnum type = CounterEmendamentiEnum.NONE)
        {
            try
            {
                var queryExtended = CreateQueryExtendedRequestEM(model, persona);
                var queryFilter = new Filter<EM>();
                queryFilter.ImportStatements(model.filtro);

                return await _unitOfWork.Emendamenti.Count(model.id,
                    persona, type, CLIENT_MODE, queryFilter, queryExtended);
            }
            catch (Exception e)
            {
                Log.Error("Logic - CountEM", e);
                throw e;
            }
        }

        public async Task<int> CountEM(string query)
        {
            try
            {
                return await _unitOfWork.Emendamenti.Count(query);
            }
            catch (Exception e)
            {
                Log.Error("Logic - CountEM", e);
                throw e;
            }
        }

        public async Task<IEnumerable<EmendamentiDto>> ScaricaEmendamenti(Guid attoUId, OrdinamentoEnum ordine,
            ClientModeEnum mode,
            PersonaDto persona, bool open_data_enabled = false,
            bool light_version = false)
        {
            var result = new List<EmendamentiDto>();

            var counter_em = await _unitOfWork.Emendamenti.Count(attoUId, persona, CounterEmendamentiEnum.NONE,
                (int)mode);

            var emList = await GetEmendamenti_RawChunk(new BaseRequest<EmendamentiDto>
            {
                id = attoUId,
                ordine = ordine,
                page = 1,
                size = counter_em
            },
                persona,
                (int)mode,
                new Uri(AppSettingsConfiguration.url_CLIENT),
                open_data_enabled,
                light_version);

            result.AddRange(emList.Data.Results);

            return result;
        }

        public async Task<IEnumerable<EmendamentiDto>> ScaricaEmendamenti(EmendamentiViewModel model,
            PersonaDto persona,
            bool open_data_enabled = false,
            bool light_version = false)
        {
            var result = new List<EmendamentiDto>();
            var emList = await GetEmendamenti_RawChunk(new BaseRequest<EmendamentiDto>
            {
                id = model.Atto.UIDAtto,
                ordine = model.Ordinamento,
                page = 1,
                size = -1,
                filtro = model.Data.Filters
            },
                persona,
                (int)model.Mode,
                new Uri(AppSettingsConfiguration.url_CLIENT),
                open_data_enabled,
                light_version);

            result.AddRange(emList.Data.Results);

            return result;
        }
        
        public async Task<IEnumerable<EmendamentiDto>> ScaricaEmendamenti_Word(EmendamentiViewModel model,
            PersonaDto persona)
        {
            var result = new List<EmendamentiDto>();
            var emList = await GetEmendamenti(new BaseRequest<EmendamentiDto>
            {
                id = model.Atto.UIDAtto,
                ordine = model.Ordinamento,
                page = 1,
                size = -1,
                filtro = model.Data.Filters
            },
                persona,
                (int)model.Mode,
                (int)model.ViewMode,
                null,
                null,
                true);

            result.AddRange(emList.Data.Results);

            return result;
        }

        /// <summary>
        ///     Restituisce la stringa da aggiornare/inserire in OpenData
        /// </summary>
        /// <param name="em"></param>
        /// <param name="em_riferimento"></param>
        /// <param name="firme"></param>
        /// <param name="proponente"></param>
        /// <param name="personeInDbLight"></param>
        /// <param name="uidEM"></param>
        /// <returns></returns>
        public async Task<string> GetEM_OPENDATA(EmendamentiDto em, ATTI atto, List<FirmeDto> firme,
            PersonaLightDto proponente)
        {
            var separatore = AppSettingsConfiguration.OpenData_Separatore;
            var result = string.Empty;
            var legislatura = await _unitOfWork.Legislature.Get(atto.SEDUTE.id_legislatura);
            var nome_em = em.N_EM;
            //Colonna IDEM
            result +=
                $"{Utility.GetText_Tipo(atto.IDTipoAtto)}-{atto.NAtto}-{legislatura.num_legislatura}-{nome_em}{separatore}";
            //Colonna Atto
            result +=
                $"{Utility.GetText_Tipo(atto.IDTipoAtto)}-{atto.NAtto}-{legislatura.num_legislatura}{separatore}";
            //Colonna Numero EM
            result += nome_em + separatore;
            //Colonna Data Deposito
            if (em.IDStato >= (int)StatiEnum.Depositato)
            {
                var dataDeposito =
                    Convert.ToDateTime(em.DataDeposito);
                result += dataDeposito.ToString("yyyy-MM-dd HH:mm") + separatore;
            }
            else
            {
                result += "--" + separatore;
            }

            //Colonna Stato
            var statiEmendamento = await _unitOfWork.Emendamenti.GetStatiEmendamento();
            result += $"{em.IDStato}-{statiEmendamento.First(s => s.IDStato == em.IDStato).Stato}{separatore}";
            //Colonna Tipo EM
            var tipiEmendamento = await _unitOfWork.Emendamenti.GetTipiEmendamento();
            result +=
                $"{em.IDTipo_EM}-{tipiEmendamento.First(t => t.IDTipo_EM == em.IDTipo_EM).Tipo_EM}{separatore}";
            //Colonna Parte
            var partiEmendabili = await _unitOfWork.Emendamenti.GetPartiEmendabili();
            result += $"{em.IDParte}-{partiEmendabili.First(p => p.IDParte == em.IDParte).Parte}{separatore}";
            //Colonna Articolo
            var articolo = string.Empty;
            if (em.UIDArticolo.HasValue)
            {
                var art = await _unitOfWork.Articoli.GetArticolo(em.UIDArticolo.Value);
                articolo = art.Articolo;
            }

            result += $"{articolo}{separatore}";

            //Colonna Comma
            var comma = string.Empty;
            if (em.UIDComma.HasValue)
            {
                var com = await _unitOfWork.Commi.GetComma(em.UIDComma.Value);
                comma = com.Comma;
            }

            result += $"{comma}{separatore}";
            //Colonna NTitolo
            result += $"{em.NTitolo}{separatore}";
            //Colonna NCapo
            result += $"{em.NCapo}{separatore}";
            //Colonna NMissione
            result += $"{em.NMissione}{separatore}";
            //Colonna NProgramma
            result += $"{em.NProgramma}{separatore}";
            //Colonna NTitoloB
            result += $"{em.NTitoloB}{separatore}";
            //Colonna Proponente
            result += $"{proponente.id_persona}-{proponente.DisplayName}{separatore}";
            //Colonna AreaPolitica
            if (em.AreaPolitica.HasValue)
                result += (AreaPoliticaIntEnum)em.AreaPolitica.Value switch
                {
                    AreaPoliticaIntEnum.Maggioranza => $"{AreaPoliticaEnum.Maggioranza}{separatore}",
                    AreaPoliticaIntEnum.Minoranza => $"{AreaPoliticaEnum.Minoranza}{separatore}",
                    AreaPoliticaIntEnum.Misto_Maggioranza => $"{AreaPoliticaEnum.Misto_Maggioranza}{separatore}",
                    AreaPoliticaIntEnum.Misto_Minoranza => $"{AreaPoliticaEnum.Misto_Minoranza}{separatore}",
                    _ => $"{separatore}"
                };
            else
                result += $"{separatore}";

            //Colonna Firmatari
            if (em.IDStato >= (int)StatiEnum.Depositato)
            {
                var firmeAnte = firme.Where(f =>
                    f.Timestamp < Convert.ToDateTime(em.DataDeposito));
                var firmePost = firme.Where(f =>
                    f.Timestamp > Convert.ToDateTime(em.DataDeposito));

                result +=
                    $"{await GetFirmatariEM_OPENDATA(firmeAnte.ToList(), RuoliIntEnum.Amministratore_PEM)}{separatore}";
                result +=
                    $"{await GetFirmatariEM_OPENDATA(firmePost.ToList(), RuoliIntEnum.Amministratore_PEM)}{separatore}";
            }
            else
            {
                result += "--" + separatore;
                result += "--" + separatore;
            }

            //Colonna Link
            result += $"{AppSettingsConfiguration.urlPEM_ViewEM}{em.UID_QRCode}";

            return result;
        }

        public async Task<string> GetFirmatariEM_OPENDATA(IEnumerable<FirmeDto> firmeDtos, RuoliIntEnum ruolo)
        {
            if (firmeDtos == null) return "--";

            if (!firmeDtos.Any()) return "--";

            var result = "";
            foreach (var firmeDto in firmeDtos)
                if (string.IsNullOrEmpty(firmeDto.Data_ritirofirma))
                {
                    if (ruolo == RuoliIntEnum.Amministratore_PEM)
                    {
                        var firmatario = await LeggiUtente(firmeDto.UID_persona);
                        result +=
                            $"{firmatario.id_persona}-{firmeDto.FirmaCert}; ";
                    }
                    else
                    {
                        result += $"{firmeDto.FirmaCert}; ";
                    }
                }
                else
                {
                    if (ruolo == RuoliIntEnum.Amministratore_PEM)
                    {
                        var firmatario = await LeggiUtente(firmeDto.UID_persona);
                        result +=
                            $"{firmatario.id_persona}-{firmeDto.FirmaCert} (ritirata); ";
                    }
                    else
                    {
                        result +=
                            $"{firmeDto.FirmaCert} (ritirata); ";
                    }
                }

            return result;
        }

        public async Task<EM> GetEM_ByQR(Guid id)
        {
            return await _unitOfWork
                .Emendamenti
                .GetByQR(id);
        }

        public async Task<List<TagDto>> GetTags()
        {
            var result = await _unitOfWork.Emendamenti.GetTags();

            return result
                .Select(_mapper.Map<TAGS, TagDto>)
                .ToList();
        }

        public async Task<HttpResponseMessage> DownloadPDFIstantaneo(EM em, PersonaDto persona)
        {
            try
            {
                var dto = await GetEM_DTO(em);
                var content = await PDFIstantaneo(dto, persona);
                var res = ComposeFileResponse(content,
                    $"{dto.N_EM.Replace("all' ", "_").Replace(" ", "_")}.pdf");
                return res;
            }
            catch (Exception e)
            {
                Log.Error("DownloadPDFIstantaneo", e);
                throw e;
            }
        }

        internal async Task<byte[]> PDFIstantaneo(EmendamentiDto em, PersonaDto persona)
        {
            var currentMethod = "PDFIstantaneo";
            try
            {
                Log.Debug($"{currentMethod} - Inizio");
                var listAttachments = new List<string>();
                if (!string.IsNullOrEmpty(em.PATH_AllegatoGenerico))
                {
                    Log.Debug($"{currentMethod} - Aggiunto [{em.PATH_AllegatoGenerico}]");
                    var complete_path = Path.Combine(
                        AppSettingsConfiguration.PercorsoCompatibilitaDocumenti,
                        Path.GetFileName(em.PATH_AllegatoGenerico));
                    listAttachments.Add(complete_path);
                }

                if (!string.IsNullOrEmpty(em.PATH_AllegatoTecnico))
                {
                    Log.Debug($"{currentMethod} - Aggiunto [{em.PATH_AllegatoTecnico}]");
                    var complete_path = Path.Combine(
                        AppSettingsConfiguration.PercorsoCompatibilitaDocumenti,
                        Path.GetFileName(em.PATH_AllegatoTecnico));
                    listAttachments.Add(complete_path);
                }

                var firme = await _logicFirme.GetFirme(em, FirmeTipoEnum.TUTTE);
                Log.Debug($"{currentMethod} - Firme [{firme.Count()}]");
                var body = await GetBodyEM(em, firme.ToList(), persona, TemplateTypeEnum.PDF);
                Log.Debug($"{currentMethod} - HaveBody [{!string.IsNullOrEmpty(body)}]");
                var stamper = new PdfStamper_Playwright();
                var result = await stamper.CreaPDFInMemory(body, em.N_EM, listAttachments);
                Log.Debug($"{currentMethod} - HaveContent [{result != null}]");
                Log.Debug($"{currentMethod} - ContentLength [{result.Length}]");
                return result;
            }
            catch (Exception e)
            {
                Log.Error("PDFIstantaneo", e);
                throw e;
            }
        }

        public async Task<Dictionary<Guid, string>> GetByJson(Guid uidStampa)
        {
            var stampa = await _unitOfWork.Stampe.Get(uidStampa);

            var listaEMFromJson = JsonConvert.DeserializeObject<List<Guid>>(stampa.Query);
            var resFromJson = new Dictionary<Guid, string>();
            foreach (var guid in listaEMFromJson)
            {
                var item = await GetEM_DTO(guid);
                var firme = await _logicFirme.GetFirme(item, FirmeTipoEnum.ATTIVI);
                var bodyHtml = await GetBodyEM(item, firme.ToList(), null, TemplateTypeEnum.PDF);
                
                resFromJson.Add(item.UIDEM, bodyHtml);
            }

            return resFromJson;
        }


        public async Task<bool> TryAcquireDepositoLock(Guid userId)
        {
            return await _unitOfWork.Emendamenti.TryAcquireDepositoLock(userId);
        }

        public async Task ReleaseDepositoLock(Guid userId)
        {
            await _unitOfWork.Emendamenti.ReleaseDepositoLock(userId);
        }

        #region Estrazione filtri specializzati per il riepilogo Emendamenti

        /// <summary>
        ///     Estrae dal filtro gli statement promossi a dati strutturati nel <see cref="QueryExtendedRequestEM" />.
        ///     Quel che resta nel filtro viene applicato come espressione da Filter&lt;EM&gt;.BuildExpression.
        /// </summary>
        private QueryExtendedRequestEM CreateQueryExtendedRequestEM(BaseRequest<EmendamentiDto> model,
            PersonaDto persona)
        {
            var qx = new QueryExtendedRequestEM
            {
                UIDPersonaCorrente = persona?.UID_persona
            };

            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.IDStato), qx.Stati, int.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.IDTipo_EM), qx.Tipi, int.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.IDParte), qx.Parti, int.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.id_gruppo), qx.GruppiProponenti, int.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.UIDPersonaProponente), qx.Proponenti, Guid.Parse);
            // La chip firmatari del pannello PEM usa la chiave del DTO (Firme), come DASI.
            // Il vecchio letterale "Firmatario" (helper AddFilter_Signers, ora rimosso) non
            // combaciava, quindi i firmatari non venivano mai estratti e il filtro era
            // silenziosamente ignorato. Cfr. issue #1610.
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.Firme), qx.Firmatari, Guid.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.UIDArticolo), qx.Articoli, Guid.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.UIDComma), qx.Commi, Guid.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.UIDLettera), qx.Lettere, Guid.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.NLettera), qx.LettereLegacy, s => s);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.NTitolo), qx.NTitoli, s => s);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.NCapo), qx.NCapi, s => s);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.NMissione), qx.NMissioni, int.Parse);
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.NProgramma), qx.NProgrammi, int.Parse);

            // #1626 - Filtri della ricerca trasversale (Area Aula): area politica e legislatura
            // a scelta multipla. Le chiavi non sono presenti nel pannello del riepilogo per atto,
            // quindi l'estrazione e' inerte sulla ricerca standard.
            ExtractAndAddFiltersEM(model, nameof(EmendamentiDto.AreaPolitica), qx.AreePolitiche, int.Parse);
            ExtractAndAddFiltersEM(model, "Legislatura", qx.Legislature, int.Parse);

            var tipoRicercaStmt = model.filtro.FirstOrDefault(f => f.PropertyId == "TipoRicercaEM");
            if (tipoRicercaStmt?.Value != null
                && int.TryParse(tipoRicercaStmt.Value.ToString(), out var tipoRicerca))
            {
                qx.TipoRicerca = tipoRicerca;
                model.filtro.Remove(tipoRicercaStmt);
            }

            // EffettiFinanziari: chip booleana, accetta "1" / "true"
            var efStmt = model.filtro.FirstOrDefault(f =>
                f.PropertyId == nameof(EmendamentiDto.EffettiFinanziari));
            if (efStmt != null)
            {
                var v = efStmt.Value?.ToString();
                qx.EffettiFinanziari = v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
                model.filtro.Remove(efStmt);
            }

            // #1644 - Sub-emendamenti: chip booleana sulla presenza di Rif_UIDEM. "Si"/true
            // restituisce i soli SUBEM, "No"/false i soli EM. La chiave del DTO e' Rif_UIDEM
            // ma il valore non e' un Guid (e' un flag dalla checkbox "Cerca solo Sub-Emendamenti"):
            // va quindi interpretata come booleana, non parsata come riferimento.
            var subEmStmt = model.filtro.FirstOrDefault(f =>
                f.PropertyId == nameof(EmendamentiDto.Rif_UIDEM));
            if (subEmStmt != null)
            {
                var v = subEmStmt.Value?.ToString();
                if (!string.IsNullOrEmpty(v))
                    qx.SoloSubEM = v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
                model.filtro.Remove(subEmStmt);
            }

            // #1718 - Con "Sub-emendamenti: Si" il numero cercato e' quello del SUBEM, che non ha mai
            // N_EM ne' Progressivo. Statement nuovo: i filtri restituiti al client restano com'erano.
            if (qx.SoloSubEM == true)
            {
                var numeri = model.filtro
                    .Where(f => f.PropertyId == nameof(EmendamentiDto.N_EM))
                    .ToList();
                foreach (var s in numeri)
                {
                    model.filtro.Remove(s);
                    model.filtro.Add(new FilterStatement<EmendamentiDto>
                    {
                        PropertyId = nameof(EmendamentiDto.N_SUBEM),
                        Operation = s.Operation,
                        Value = s.Value,
                        Connector = s.Connector
                    });
                }
            }

            // Tags: payload JSON serializzato (array di TagDto)
            var tagsStmt = model.filtro.FirstOrDefault(f => f.PropertyId == "Tags");
            if (tagsStmt != null)
            {
                if (tagsStmt.Value != null)
                {
                    qx.Tags = JsonConvert.DeserializeObject<List<TagDto>>(tagsStmt.Value.ToString())
                              ?? new List<TagDto>();
                }
                model.filtro.Remove(tagsStmt);
            }

            // Flag personali: MyEM, EMDaFirmare
            var myEm = model.filtro.Where(f => f.PropertyId == "MyEM").ToList();
            if (myEm.Count > 0)
            {
                qx.MyEM = true;
                foreach (var s in myEm) model.filtro.Remove(s);
            }

            var daFirmare = model.filtro.Where(f => f.PropertyId == "EMDaFirmare").ToList();
            if (daFirmare.Count > 0)
            {
                qx.EMDaFirmare = true;
                foreach (var s in daFirmare) model.filtro.Remove(s);
            }

            // Testo libero (uno o due statement con eventuale connettore AND/OR)
            var testi = model.filtro
                .Where(f => f.PropertyId == nameof(EmendamentiDto.TestoEM_originale))
                .ToList();
            if (testi.Count > 0)
            {
                qx.TestoLibero1 = testi[0].Value?.ToString();
                if (testi.Count > 1)
                {
                    qx.TestoLibero2 = testi[1].Value?.ToString();
                    qx.TestoLiberoConnettore = (int)testi[1].Connector;
                }
                foreach (var s in testi) model.filtro.Remove(s);
            }

            // UIDAtto: non viene rimosso dal filtro perche' serve anche al repository
            // come PropertyId esplicito per il calcolo del flusso TRATTAZIONE.
            var attoStmt = model.filtro.FirstOrDefault(f => f.PropertyId == nameof(EmendamentiDto.UIDAtto));
            if (attoStmt?.Value != null && Guid.TryParse(attoStmt.Value.ToString(), out var attoUid))
                qx.UIDAtto = attoUid;

            return qx;
        }

        /// <summary>
        ///     Estrae dal filtro gli statement con il <paramref name="propertyId" /> indicato, converte i valori
        ///     tramite <paramref name="convertFunc" /> e li accoda alla lista destinazione; gli statement estratti
        ///     vengono rimossi.
        /// </summary>
        private void ExtractAndAddFiltersEM<T>(BaseRequest<EmendamentiDto> model, string propertyId,
            List<T> targetList, Func<string, T> convertFunc)
        {
            try
            {
                var matching = model.filtro
                    .Where(s => s.PropertyId == propertyId)
                    .ToList();
                if (matching.Count == 0) return;

                foreach (var s in matching)
                {
                    if (s.Value == null) continue;
                    var raw = s.Value.ToString();
                    if (string.IsNullOrEmpty(raw)) continue;

                    foreach (var token in raw.Split(','))
                    {
                        var trimmed = token.Trim();
                        if (string.IsNullOrEmpty(trimmed)) continue;
                        try
                        {
                            targetList.Add(convertFunc(trimmed));
                        }
                        catch
                        {
                            // valore non parsabile: ignoro senza interrompere l'estrazione
                        }
                    }
                }

                foreach (var s in matching) model.filtro.Remove(s);
            }
            catch (Exception e)
            {
                Log.Error($"Logic - ExtractAndAddFiltersEM ({propertyId})", e);
            }
        }

        #endregion
    }
}