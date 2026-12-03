var baseUrl = "";
const MESSAGGIO_ERRORE_500 = "Errore generico. Contattare l'amministratore di sistema.";

var templateSeduteAttive =
    "<li class='collection-item'><div><p><label><input name='gruppoSeduteAttive' type='radio' value='{VALUE}' {CHECKED}/><span>{TEXT}</span></label></p></div></li>";

document.addEventListener("DOMContentLoaded",
    function() {
        // INITIALIZE MATERIALIZE v1.0.0 - https://materializecss.com/
        M.AutoInit();
        loaderView(false);

        Accessibilita_Truncate();
        Accessibilita_TabIndex();
        Accessibilita_Tooltip();
        ensureButtonAttributes();
    });

function Accessibilita_Truncate() {
	document.querySelectorAll('.btn-flat').forEach(element => {
		element.classList.add('truncate');
	});
}

function Accessibilita_TabIndex() {
	const interactiveElements = document.querySelectorAll(
		"a, button, input, select, textarea, [tabindex]"
	);

	let tabindex = 1;
	interactiveElements.forEach(el => {
		// Assegna tabindex solo se non è già impostato
		if (!el.hasAttribute("tabindex")) {
			el.setAttribute("tabindex", tabindex);
			tabindex++;
		}
	});
}

function Accessibilita_Tooltip() {
	// Seleziona tutti gli elementi con l'attributo data-tooltip
	const tooltipElements = document.querySelectorAll("[data-tooltip]");

	tooltipElements.forEach(el => {
		const tooltipText = el.getAttribute("data-tooltip");

		// Aggiungi aria-label solo se non esiste già
		if (tooltipText && !el.hasAttribute("aria-label")) {
			el.setAttribute("aria-label", tooltipText);
		}
	});
}

// Funzione per controllare e aggiungere attributi ai pulsanti
function ensureButtonAttributes() {
	// Seleziona tutti i pulsanti nella pagina
	const buttons = document.querySelectorAll('button');

	// Itera attraverso ogni pulsante
	buttons.forEach(button => {
		// Controlla e aggiunge l'attributo type="button" se non esiste
		if (!button.hasAttribute('type')) {
			button.setAttribute('type', 'button');
		}

		// Controlla e aggiunge l'attributo role="button" se non esiste
		if (!button.hasAttribute('role')) {
			button.setAttribute('role', 'button');
		}
	});
}

function getUrlParameter(name) {
	const urlParams = new URLSearchParams(window.location.search);
	return urlParams.get(name);
}

function loaderView(enable) {
    if (enable) {
        $("body").removeClass("loaded");
    } else {
        $("body").addClass("loaded");
    }
}

// Componente unico per la barra di paginazione delle griglie aggiornate via AJAX
// (PEM/Emendamenti, DASI consiglieri, DASI UOLA/admin). Centralizza il rendering, prima
// duplicato in tre copie di creaPaginazione, e il ciclo di vita dei tooltip Materialize
// (issue #1614): distrugge le istanze Tooltip della barra precedente prima di rigenerarla
// e re-inizializza quelle nuove, evitando le label ".material-tooltip" "appese" nel body.
//
// opts:
//   data        : responseData del riepilogo (usa data.Data.Paging e data.Data.Results)
//   onPage      : function(numeroPagina) per navigare a una pagina
//   onSize      : function(taglio) al cambio di risultati per pagina
//   containerId : id del contenitore (default "paginazione-container-top")
//   sizes       : tagli selezionabili (default [20, 50, 100])
//   afterHtml   : HTML extra accodato nel contenitore (es. gli <input hidden> usati da DASI)
function renderPaginazione(opts) {
    opts = opts || {};
    var container = document.getElementById(opts.containerId || "paginazione-container-top");
    if (!container) {
        return;
    }

    // Ciclo di vita tooltip: distruggi le istanze esistenti PRIMA di rigenerare il contenuto,
    // cosi' Materialize rimuove i relativi .material-tooltip dal body (niente label "appese").
    if (window.M) {
        container.querySelectorAll(".tooltipped").forEach(function (el) {
            var tooltipInstance = M.Tooltip.getInstance(el);
            if (tooltipInstance) {
                tooltipInstance.destroy();
            }
        });
    }

    var data = opts.data;
    if (!data || !data.Data || !data.Data.Results || data.Data.Results.length === 0) {
        container.innerHTML = "";
        return;
    }

    var paging = data.Data.Paging;
    var totalePagine = paging.Last_Page || 1;
    var paginaCorrente = paging.Page;
    var totaleRisultati = paging.Total;
    var risultatiPerPagina = paging.Limit;
    var sizes = opts.sizes || [20, 50, 100];
    var ddlId = "ddlPaginazione-" + (opts.containerId || "paginazione-container-top");

    function freccia(pagina, icona, etichetta) {
        return '<li class="waves-effect"><a data-pag-goto="' + pagina + '" style="cursor:pointer;padding:0 8px;">'
            + '<i class="material-icons tooltipped" data-position="top" data-tooltip="' + etichetta
            + '" aria-label="' + etichetta + '">' + icona + '</i></a></li>';
    }

    var nav = '<ul class="pagination" style="margin:0;display:inline-flex;align-items:center;line-height:1;"'
        + ' data-totale-pagine="' + totalePagine + '" data-totale-risultati="' + totaleRisultati
        + '" data-risultati-pagina="' + risultatiPerPagina + '" data-pagina-corrente="' + paginaCorrente + '">';
    if (paging.Has_Prev) {
        nav += freccia(1, "first_page", "Prima pagina") + freccia(paginaCorrente - 1, "chevron_left", "Pagina precedente");
    }
    nav += '<li style="padding:0 12px;line-height:36px;">Pagina '
        + '<input type="number" data-pag-input min="1" max="' + totalePagine + '" value="' + paginaCorrente
        + '" style="width:55px;text-align:center;height:28px;margin:0 4px;"> di ' + totalePagine + '</li>';
    if (paging.Has_Next) {
        nav += freccia(paginaCorrente + 1, "chevron_right", "Prossima pagina") + freccia(totalePagine, "last_page", "Ultima pagina");
    }
    nav += '<li style="margin-left:8px;line-height:36px;"><span class="chip deep-purple lighten-4" style="margin:0;line-height:32px;height:32px;">'
        + totaleRisultati + ' risultati</span></li></ul>';

    var dropdown = '<span class="chip deep-purple lighten-4 center" style="display:inline-flex;align-items:center;height:32px;line-height:32px;margin:0;padding:0 8px;min-width:unset;">'
        + '<span style="margin-right:4px;">Paginazione</span>'
        + '<a class="dropdown-trigger chip white" data-target="' + ddlId
        + '" style="font-size:small;margin:0;height:24px;line-height:24px;padding:0 8px;min-width:unset;">' + risultatiPerPagina + '</a>'
        + '<ul id="' + ddlId + '" class="dropdown-content">';
    sizes.forEach(function (limite) {
        var selected = risultatiPerPagina == limite ? ' class="selected"' : '';
        dropdown += '<li' + selected + '><a data-pag-size="' + limite + '" style="cursor:pointer;">' + limite + '</a></li>';
    });
    dropdown += '</ul></span>';

    container.innerHTML = '<div class="row valign-wrapper" style="margin:6px 0;">'
        + '<div class="col s8 left-align">' + nav + '</div>'
        + '<div class="col s4 right-align">' + dropdown + '</div></div>'
        + (opts.afterHtml || "");

    // Re-inizializza i componenti Materialize della barra appena creata (tooltip + dropdown).
    if (window.M) {
        M.AutoInit(container);
    }

    // Callback agganciate via JS (niente onclick inline): navigazione e cambio taglio.
    container.querySelectorAll("[data-pag-goto]").forEach(function (link) {
        link.addEventListener("click", function () {
            if (typeof opts.onPage === "function") {
                opts.onPage(parseInt(link.getAttribute("data-pag-goto"), 10));
            }
        });
    });
    var pageInput = container.querySelector("[data-pag-input]");
    if (pageInput) {
        pageInput.addEventListener("change", function () {
            var p = parseInt(pageInput.value, 10);
            if (isNaN(p) || p < 1) {
                p = 1;
            }
            if (p > totalePagine) {
                p = totalePagine;
            }
            if (typeof opts.onPage === "function") {
                opts.onPage(p);
            }
        });
    }
    container.querySelectorAll("[data-pag-size]").forEach(function (link) {
        link.addEventListener("click", function () {
            if (typeof opts.onSize === "function") {
                opts.onSize(parseInt(link.getAttribute("data-pag-size"), 10));
            }
        });
    });
}

function waiting(enable, message) {
    var instance = M.Modal.getInstance($("#waiting"));
    if (enable) {
        $("#waiting_info_message").text(message);
        instance.options.dismissible = false;
        instance.options.preventScrolling = true;
        instance.open();
    } else {
        instance.close();
    }
}

function update_waiting_message(message) {
    $("#waiting_info_message").text(message);
}

var gruppi_theme = "";
var trattazione_theme = "";

function AggiornaPosizioneTemi(baseUrl) {
    gruppi_theme = baseUrl + "/Content/gruppi-theme.css";
    trattazione_theme = baseUrl + "/Content/trattazione-theme.css";
}

// Gestione apertura navigazione laterale DX (Ricerche/Filtri)
function openSearch() {
    var elems = document.querySelector("#slide-out-DX");
    var instances = M.Sidenav.init(elems,
        {
            edge: "right",
            draggable: true,
            onOpenStart: function() {
                // Menu laterale SX sotto a layer opaco
                $("#slide-out").css("z-index", 997);
            },
            onCloseEnd: function() {
                // Ripristino menu laterale SX
                $("#slide-out").css("z-index", 999);
            }
        });

    instances.open();
}

function SpostaUP_EM() {
    var selezionaTutti = getSelezionaTutti();
    var listaEM = getListaEmendamenti();
    if (listaEM.length > 1 || selezionaTutti) {
        ErrorAlert("Puoi spostare solo 1 emendamento alla volta");
        return;
    }
    if (listaEM.length == 0) {
        ErrorAlert("Seleziona 1 emendamento da spostare");
        return;
    }

    $.ajax({
        url: baseUrl + "/emendamenti/ordina-up?id=" + listaEM[0],
        type: "GET",
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function (data) {
        if (data.message) {
            ErrorAlert(data.message);
        } else {
            location.reload();
        }
    }).fail(function (err) {
        console.log("error", err);
        ErrorAlert(err.message);
    });
}

function SpostaDOWN_EM() {
    var selezionaTutti = getSelezionaTutti();
    var listaEM = getListaEmendamenti();
    if (listaEM.length > 1 || selezionaTutti) {
        ErrorAlert("Puoi spostare solo 1 emendamento alla volta");
        return;
    }
    if (listaEM.length == 0) {
        ErrorAlert("Seleziona 1 emendamento da spostare");
        return;
    }

    $.ajax({
        url: baseUrl + "/emendamenti/ordina-down?id=" + listaEM[0],
        type: "GET",
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function (data) {
        if (data.message) {
            ErrorAlert(data.message);
        } else {
            location.reload();
        }
    }).fail(function (err) {
        console.log("error", err);
        ErrorAlert(err.message);
    });
}

function Sposta_EM() {
    var selezionaTutti = getSelezionaTutti();
    var listaEM = getListaEmendamenti();
    if (listaEM.length > 1 || selezionaTutti) {
        ErrorAlert("Puoi spostare solo 1 emendamento alla volta");
        return;
    }
    if (listaEM.length == 0) {
        ErrorAlert("Seleziona 1 emendamento da spostare");
        return;
    }
    swal("Sposta emendamento selezionato in una posizione precisa",
        {
            content: {
                element: "input",
                attributes: { type: "number" }
            },
            buttons: { cancel: "Annulla", confirm: "Ok" }
        })
        .then((value) => {
            if (value == null || value == "")
                return;

            $.ajax({
                url: baseUrl + "/emendamenti/sposta?id=" + listaEM[0] + "&pos=" + value,
                type: "GET",
                contentType: "application/json; charset=utf-8",
                dataType: "json"
            }).done(function (data) {
                if (data.message) {
                    ErrorAlert(data.message);
                } else {
                    location.reload();
                }
            }).fail(function (err) {
                console.log("error", err);
                ErrorAlert(err.message);
            });
        });
}

async function openMetaDati(emendamentoUId) {
    var em = await GetEM(emendamentoUId);
    await LoadMetaDatiEM(em);
    $("#modalMetaDati").modal("open");

    // Li toglie LoadMetaDatiEM alla prossima apertura, insieme agli altri gestori del modale
    $("#btnSposta_MetaDatiPartial").on("click.metaDatiEM",
        function() {
            Sposta_EMTrattazione(em);
        });
    $("#btnSpostaUP_MetaDatiPartial").on("click.metaDatiEM",
        function() {
            SpostaUP_EMTrattazione(em);
        });
    $("#btnSpostaDOWN_MetaDatiPartial").on("click.metaDatiEM",
        function() {
            SpostaDOWN_EMTrattazione(em);
        });
}

// Dalla vista di ordinamento (drag&drop) si resta li': il reload riporterebbe alla griglia di lavoro.
async function AggiornaVistaEM(uidEm) {
    if (!$("#pnlOrdinamento").is(":visible") || typeof CaricaEmendamenti !== "function") {
        location.reload();
        return;
    }

    $("#modalMetaDati").modal("close");
    waiting(true);
    await CaricaEmendamenti();
    waiting(false);

    var riga = uidEm ? $("#tableOrdinamento > li[data-uidem='" + uidEm + "']") : $();
    if (riga.length == 0)
        return;
    riga[0].scrollIntoView({ block: "center" });
    riga.addClass("yellow lighten-4");
    setTimeout(function() {
            riga.removeClass("yellow lighten-4");
        },
        2000);
}

function Sposta_EMTrattazione(em) {
    $("#modalMetaDati").modal("close");

    swal("Sposta emendamento selezionato in una posizione precisa",
            {
                content: {
                    element: "input",
                    attributes: { type: "number" }
                },
                buttons: { cancel: "Annulla", confirm: "Ok" }
            })
        .then((value) => {
            console.log("response", value);
            if (value == null || value == "") {
                $("#modalMetaDati").modal("open");
                return;
            }

            $.ajax({
                url: baseUrl + "/emendamenti/sposta?id=" + em.UIDEM + "&pos=" + value,
                type: "GET",
                contentType: "application/json; charset=utf-8",
                dataType: "json"
            }).done(function(data) {
                if (data.message) {
                    swal({
                        title: "Errore",
                        text: data.message,
                        icon: "error"
                    });
                } else {
                    AggiornaVistaEM(em.UIDEM);
                }
            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        });
}

function SpostaUP_EMTrattazione(em) {
            $.ajax({
            url: baseUrl + "/emendamenti/ordina-up?id=" + em.UIDEM,
            type: "GET",
            contentType: "application/json; charset=utf-8",
            dataType: "json"
        }).done(function (data) {
            if (data.message) {
                ErrorAlert(data.message);
            } else {
                AggiornaVistaEM(em.UIDEM);
            }
        }).fail(function (err) {
            console.log("error", err);
            MostraErrore(err);
        });    
}

function SpostaDOWN_EMTrattazione(em) {

    $.ajax({
        url: baseUrl + "/emendamenti/ordina-down?id=" + em.UIDEM,
        type: "GET",
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
        } else {
            AggiornaVistaEM(em.UIDEM);
        }
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function highlight(text) {
    if (isEmptyOrSpaces(text))
        return;
    var regex = new RegExp(text, "g");
    var innerHTML = $("#contentTable").html().replace(regex, "<span class='highlight'>" + text + "</span>");
    $("#contentTable").html(innerHTML);
}

function isEmptyOrSpaces(str) {
    if (str) {
        return str === null || str.match(/^ *$/) !== null;
    } else
        return true;
}

async function GetEM(emUId) {
    return new Promise(async function(resolve, reject) {
        $.ajax({
            url: baseUrl + "/emendamenti/" + emUId + "/meta-data",
            type: "GET"
        }).done(function(result) {
            resolve(result);
        }).fail(function(err) {
            console.log("error", err);
            MostraErrore(err);
        });
    });
}

async function GetAttiCartacei() {
    return new Promise(async function(resolve, reject) {
        $.ajax({
            url: baseUrl + "/dasi/cartacei",
            type: "GET"
        }).done(function(result) {
            resolve(result);
        }).fail(function(err) {
            console.log("error", err);
            MostraErrore(err);
        });
    });
}

async function GetAtto(attoUId) {
    return new Promise(async function(resolve, reject) {
        $.ajax({
            url: baseUrl + "/dasi/" + attoUId + "/meta-data",
            type: "GET"
        }).done(function(result) {
            resolve(result);
        }).fail(function(err) {
            console.log("error", err);
            MostraErrore(err);
        });
    });
}

function goIntoOtherTab(link) {
    window.open(link, '_blank').focus();
}

function goIntoOtherTabWithName(link, name, codice_gruppo) {

    link = link + "?name=" + name;
    link = link + "&codice_gruppo=" + codice_gruppo;
    window.open(link, '_blank').focus();
}

function go(link, switchMode) {
    if (switchMode == true) {
        if (!link) return;
        if (link.includes("mode=1")) {
            link = link.replace("mode=1", "mode=2");
        } else if (link.includes("mode=2")) {
            link = link.replace("mode=2", "mode=1");
        } 
    } else {
        if (!link) return;
        if (link.includes("mode")) {
            //esco
        }
    }

    setTimeout(function() {
            $("body").removeClass("loaded");
        },
        200);
    document.location = link;
}

async function AbilitaTrattazione(mode) {
    localStorage.setItem('clientMode', mode);
    // Reset filtri/ordinamento/colonne PEM su switch modalita'
    localStorage.removeItem('filtriChipsEM');
    localStorage.removeItem('selectedSortColumnsEM');
    localStorage.removeItem('selectedColumnsEM');
    // Reset filtri/ordinamento/colonne DASI su switch modalita'
    localStorage.removeItem('filtriDasi');
    localStorage.removeItem('selectedSortColumns');
    localStorage.removeItem('selectedColumns');
    localStorage.removeItem('pagingDasi');
    if (mode === 2) {
        var data = await GetSeduteAttiveDashboard();
        if (data.Results.length > 0) {
            var seduta = data.Results[0];
            go("/attitrattazione/view?id=" + seduta.UIDSeduta);
        } else {
            go("/attitrattazione/archivio");
        }
    } else {
        localStorage.setItem('filtriDasi', JSON.stringify([]));
        go("/home");
    }
}

//EVENTI

function DeselectALLEM() {
    $("#checkAll").prop("checked", false);
    $('input[id^="chk_EM_"]').not(this).prop("checked", false);
    setSelezionaTutti(false);
    setListaEmendamenti([]);
    AbilitaComandiMassivi(null);
}

function DeselectALLDASI() {
    $("#checkAll").prop("checked", false);
    $('input[id^="chk_Atto_"]').not(this).prop("checked", false);
    setSelezionaTutti(false);
    setListaAtti([]);
    AbilitaComandiMassivi_DASI(null);
}

function AbilitaComandiMassivi(uidEM) {
    var selezionaTutti = getSelezionaTutti();
    if (uidEM) {
        var chk = $("#chk_EM_" + uidEM);
        
        if (chk[0].checked) {
            if (selezionaTutti) {
                removeEM(uidEM); //listaEsclusiva
            } else {
                addEM(uidEM); //listaInsclusiva
            }
        } else {
            if (selezionaTutti) {
                addEM(uidEM); //listaEsclusiva
            } else {
                removeEM(uidEM); //listaInsclusiva
            }
        }
    }

    var lchk = getListaEmendamenti();

    if (lchk.length > 0 || $("#checkAll")[0].checked || selezionaTutti) {
        //btnComandiMassiviAdmin_Button
               
        $("#btnComandiMassiviAdmin").show();
        $("#btnComandiMassivi").show();
        $('.fixed-action-btn').floatingActionButton({
            hoverEnabled: false
          });
        //$('.fixed-action-btn').floatingActionButton(); // https://github.com/Consiglio-Regionale-della-Lombardia/PEM/issues/887
        $("#btnNuovoEM").hide();
    } else {
        $("#btnComandiMassiviAdmin").hide();
        $("#btnComandiMassivi").hide();
        $("#btnNuovoEM").show();
    }
}

function checkSelectedEM() {
    var selezionaTutti = getSelezionaTutti();
    var lista = getListaEmendamenti();

    $("#checkAll").prop("checked", selezionaTutti);
    $('input[id^="chk_EM_"]').not(this).prop("checked", selezionaTutti);
    $.each(lista,
        function(index, item) {
            $("#chk_EM_" + item).prop("checked", selezionaTutti ? false : true);
        });

    AbilitaComandiMassivi(null);
}

function checkSelectedDASI() {
    var selezionaTutti = getSelezionaTutti_DASI();
    var lista = getListaAtti();

    $("#checkAll").prop("checked", selezionaTutti);
    $('input[id^="chk_Atto_"]').not(this).prop("checked", selezionaTutti);
    $.each(lista,
        function(index, item) {
            $("#chk_Atto_" + item).prop("checked", selezionaTutti ? false : true);
        });

    AbilitaComandiMassivi_DASI(null);
}

function addEM(uidEM) {
    var lista = getListaEmendamenti();
    lista.push(uidEM);
    setListaEmendamenti(lista);
}

function removeEM(uidEM) {
    var lista = getListaEmendamenti();
    var findIndex = jQuery.inArray(uidEM, lista);
    lista.splice(findIndex, 1);
    setListaEmendamenti(lista);
}

function addAtto(uidAtto) {
    var lista = getListaAtti();
    lista.push(uidAtto);
    setListaAtti(lista);
}

function removeAtto(uidAtto) {
    var lista = getListaAtti();
    var findIndex = jQuery.inArray(uidAtto, lista);
    lista.splice(findIndex, 1);
    setListaAtti(lista);
}

function RevealFirmatari(uidem) {
    var panel = $("#panelRevealFirmatari_" + uidem);
    panel.show();
    var panelTag = $("#panelRevealTags_" + uidem);
    panelTag.hide();
    $("#titleReveal_" + uidem).text("Firmatari");
    return new Promise(function(resolve, reject) {
        $.ajax({
            url: baseUrl + "/emendamenti/firmatari",
            data: { id: uidem, tipo: 3, tag: true },
            type: "GET"
        }).done(function(data) {
            panel.empty();
            if (data.length > 0) {
                panel.append(data);
            } else {
                //Pannello di cortesia
                panel.append(
                    "<div>L'emendamento non è stato ancora firmato</div>");
            }
        }).fail(function(err) {
            console.log("error", err);
            MostraErrore(err);
        });
    });
}

function RevealTags(uidem) {
    var panel = $("#panelRevealFirmatari_" + uidem);
    panel.hide();
    var panelTag = $("#panelRevealTags_" + uidem);
    panelTag.show();
    $("#titleReveal_" + uidem).text("Tags");
}

function AccettaPropostaFirmaAttoDASI(idNotifica) {

    swal("Sei sicuro di voler accettare la proposta di firma?",
        {
            buttons: {
                cancel: "Annulla",
                confirm: {
                    className: "blue white-text",
                    title: "Accetta",
                    value: true
                }
            }
        }).then((value) => {
        if (value == true) {
            var url = baseUrl + '/notifiche/accetta-proposta?id=' + idNotifica;
            $.ajax({
                url: url,
                type: "GET"
            }).done(function(result) {

                location.reload();

            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        }
    });

}

function AccettaRitiroFirmaAttoDASI(idNotifica) {

    swal("Sei sicuro di voler accettare la richiesta di ritiro firma?",
        {
            buttons: {
                cancel: "Annulla",
                confirm: {
                    className: "red white-text",
                    title: "Accetta",
                    value: true
                }
            }
        }).then((value) => {
        if (value == true) {
            var url = baseUrl + '/notifiche/accetta-ritiro?id=' + idNotifica;
            $.ajax({
                url: url,
                type: "GET"
            }).done(function(result) {

                location.reload();

            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        }
    });

}

function NTitolo_OnChange(item) {
    TestoEmendamento_ParteEM(item.value, "Il titolo");
}

function NCapo_OnChange(item) {
    TestoEmendamento_ParteEM(item.value, "Il capo");
}

function TestoEmendamento_ParteEM(value, text) {
    // #1666 - EM/SUBEM cartaceo: non sovrascrivere la frase standard del proponente con l'autocompletamento del testo
    if ($("#Emendamento_TestoEM_originale_ifr").contents().find("#trumbowyg").text().length < 200 && !window.bloccaTestoAutomaticoEM) {
        var tipoEMList = $('input[name="Emendamento.IDTipo_EM"]');
        $.each(tipoEMList,
            function(index, itemTipoEM) {
                if (itemTipoEM.checked) {
                    var testo = text + " " + value;
                    if (itemTipoEM.value == 1) {
                        $("#Emendamento_TestoEM_originale_ifr").contents().find("#trumbowyg")
                            .text(testo + " è soppresso.");
                    } else if (itemTipoEM.value == 2) {
                        $("#Emendamento_TestoEM_originale_ifr").contents().find("#trumbowyg")
                            .text(testo + " è modificato come segue: ");
                    } else if (itemTipoEM.value == 3) {
                        $("#Emendamento_TestoEM_originale_ifr").contents().find("#trumbowyg")
                            .text(testo + " viene emendato aggiungendo: ");
                    } else if (itemTipoEM.value == 4) {
                        $("#Emendamento_TestoEM_originale_ifr").contents().find("#trumbowyg")
                            .text(testo + " è sostituito.");
                    }
                }
            });
    }
}

async function Articoli_OnChange(value, valueCommaSelected, valueLetteraSelected) {
    console.log("ARTICOLI", value,valueCommaSelected, valueLetteraSelected)
    if (value == 0 || value == null || value == undefined) {
        $("#pnlCommi").hide();
        $("#CommiList").empty();
        $("#CommiList").formSelect();
        return;
    }

    $("#ArticoliList").val(value);
    var elemsArt = document.querySelectorAll("#ArticoliList");
    M.FormSelect.init(elemsArt, null);

    var commi = await GetCommi(value);
    if (commi.length > 0) {
        $("#pnlCommi").show();
        var commiSelect = $("#CommiList");
        commiSelect.empty();

        if (valueCommaSelected != 0)
            commiSelect.append('<option value="0">Seleziona comma</option>');
        else
            commiSelect.append('<option selected="selected" value="0">Seleziona comma</option>');

        $.each(commi,
            function (index, item) {
                var template = "";
                if (item.UIDComma == valueCommaSelected)
                    template = "<option selected='selected'></option>";
                else
                    template = "<option></option>";
                commiSelect.append($(template).val(item.UIDComma).html(item.Comma));
            });

        var elems = document.querySelectorAll("#CommiList");
        M.FormSelect.init(elems, null);
        
        await Commi_OnChange(valueCommaSelected, valueLetteraSelected);
    } else {
        $("#CommiList").empty();
        $("#CommiList").formSelect();
        $("#pnlCommi").hide();
    }
}

async function Commi_OnChange(value, valueLetteraSelected) {
    console.log("COMMI", value, valueLetteraSelected)
    if (value == 0 || value == null || value == undefined) {
        $("#pnlLettere").hide();
        $("#LettereList").empty();
        $("#LettereList").formSelect();
        return;
    }
    var lettere = await GetLettere(value);

    if (lettere.length > 0) {
        $("#pnlLettereOLD").hide();
        $("#pnlLettere").show();
        var lettereSelect = $("#LettereList");
        lettereSelect.empty();

        if (valueLetteraSelected)
            lettereSelect.append('<option value="0">Seleziona lettera</option>');
        else
            lettereSelect.append('<option selected="selected" value="0">Seleziona lettera</option>');

        $.each(lettere,
            function(index, item) {
                var template = "";
                if (item.UIDLettera == valueLetteraSelected)
                    template = "<option selected='selected'></option>";
                else
                    template = "<option></option>";
                lettereSelect.append($(template).val(item.UIDLettera).html(item.Lettera));
            });

        var elems = document.querySelectorAll("#LettereList");
        M.FormSelect.init(elems, null);
    } else {
        $("#pnlLettere").hide();
        $("#LettereList").empty();
        $("#LettereList").formSelect();

        var letteraOLD = $("#txtLetteraOLD").val();
        if (letteraOLD != null && letteraOLD != "")
            $("#pnlLettereOLD").show();
    }
}

function EsportaXLS() {
    swal("In che ordine devo esportare gli emendamenti?",
            {
                buttons: {
                    cancel: "Annulla",
                    presentazione: {
                        text: "Presentazione",
                        value: "1",
                    },
                    votazione: {
                        text: "Votazione",
                        value: "2",
                    }
                }
            })
        .then((value) => {

            if (value == null || value == "")
                return;
            go("emendamenti/esporta-xls");
        });
}

function EsportaXLS_Segreteria() {
    go("emendamenti/esporta-xls-segreteria");
}

function EsportaDOC(attoUId) {
    swal("In che ordine devo esportare gli emendamenti?",
            {
                buttons: {
                    cancel: "Annulla",
                    presentazione: {
                        text: "Presentazione",
                        value: "0",
                    },
                    votazione: {
                        text: "Votazione",
                        value: "1",
                    }
                }
            })
        .then((value) => {

            if (value == null || value == "")
                return;
            window.open("emendamenti/esportaDOC?id=" + attoUId + "&ordine=" + value, "_blank");
        });
}

function DownloadStampa(stampaUId) {
    go("/stampe/" + stampaUId);
}

function ResetStampa(stampaUId, url) {
    $.ajax({
        url: baseUrl + "/stampe/reset",
        data: { id: stampaUId },
        type: "GET"
    }).done(function(result) {
        console.log("RESET COMPLETE", result);
        go(url);
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function CambioStato(uidem, stato) {
    waiting(true);
    var obj = {};
    obj.Stato = stato;
    obj.Lista = [];
    obj.Lista.push(uidem);

    $.ajax({
        url: baseUrl + "/emendamenti/modifica-stato",
        type: "POST",
        data: JSON.stringify(obj),
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        waiting(false);
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
        } else if (data.aggiornati === 0) {
            // L'api ha scartato l'emendamento (es. non depositato): inutile mostrare il nuovo stato.
            swal({
                title: "Stato non modificato",
                text: (data.dettagli || []).join(', ') || "L'emendamento non e' stato aggiornato.",
                icon: "warning"
            });
        } else {
            var label = $("#tdStato_" + uidem + ">label");
            var textStato = "";
            var cssStato = "";
            if (stato == 1) {
                textStato = "Depositato";
                cssStato = "depositatoT";
            } else if (stato == 2) {
                textStato = "Approvato";
                cssStato = "approvatoT";
            } else if (stato == 3) {
                textStato = "Non approvato";
                cssStato = "NOapprovatoT";
            } else if (stato == 4) {
                textStato = "Ritirato";
                cssStato = "ritiratoT";
            } else if (stato == 5) {
                textStato = "Decaduto";
                cssStato = "decadutoT";
            } else if (stato == 6) {
                textStato = "Inammissibile";
                cssStato = "inammissibileT";
            } else if (stato == 7) {
                textStato = "Approvato con modifiche";
                cssStato = "approvatomodT";
            }
            $(label).removeClass();
            $(label).text(textStato);
            $(label).addClass(cssStato);
        }
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function CambioStatoDASI(uidatto, stato) {
    waiting(true);
    var obj = {};
    obj.Stato = stato;
    obj.Lista = [];
    obj.Lista.push(uidatto);

    $.ajax({
        url: baseUrl + "/dasi/modifica-stato",
        type: "POST",
        data: JSON.stringify(obj),
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        waiting(false);
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
        } else {
            go(data);
        }
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function GetCounterAlert(lista, selezionaTutti) {
    var text_counter = "";
    // NaN fix: nella griglia consiglieri client-side i vecchi campi nascosti
    // (#hdLimitePaginazioneDocumenti / #hdTotaleDocumenti) possono non esistere ancora.
    // Il totale robusto si legge dalla paginazione corrente, come in GetCounterAlertStampa.
    var total_entities = parseInt($('ul.pagination').first().data('totale-risultati'));
    if (isNaN(total_entities)) {
        total_entities = parseInt($("#hdTotaleDocumenti").val());
    }
    if (isNaN(total_entities)) {
        total_entities = 0;
    }
    var size = parseInt($("#hdLimitePaginazioneDocumenti").val());
    if (isNaN(size)) {
        size = total_entities; // nessun cap qui se il limite non e' disponibile (gestito a valle)
    }

    if (selezionaTutti && lista.length == 0) {
        if (total_entities < size) {
            text_counter = total_entities;
        } else {
            text_counter = size;
        }
    } else if (selezionaTutti && lista.length > 0) {
        if (total_entities < size) {
            text_counter = total_entities;
        } else {
            text_counter = size;
        }
        text_counter = text_counter - lista.length;
    } else {
        text_counter = lista.length;
    }

    return text_counter;
}

function GetCounterAlertStampa(lista, selezionaTutti) {
    var text_counter = "";

    // v2026.5.1: il totale viene letto dall'attributo data-totale-risultati
    // della <ul class="pagination"> (sempre valorizzato lato server in
    // _PaginationBar.cshtml). Il vecchio fallback su #hdTotaleDocumenti
    // restava undefined quando la paginazione bottom non era ancora
    // renderizzata e produceva NaN nel titolo della modale stampa.
    var total_entities = parseInt($('ul.pagination').first().data('totale-risultati'));
    if (isNaN(total_entities)) {
        total_entities = parseInt($("#hdTotaleDocumenti").val());
    }
    if (isNaN(total_entities)) {
        total_entities = 0;
    }

    if (selezionaTutti && lista.length == 0) {
        text_counter = total_entities;
    } else if (selezionaTutti && lista.length > 0) {
        text_counter = total_entities - lista.length;
    } else {
        text_counter = lista.length;
    }

    return text_counter;
}

// #1678: unico punto di invio del cambio stato emendamenti. Ritorna una promise vera, cosi' i
// comandi massivi possono aspettare la fine di un blocco prima di mandare il successivo: le
// richieste sovrapposte si accodano sul lock di sessione e piantano il resto dell'applicazione.
async function inviaCambioStatoEM(payload) {
    const response = await fetch(baseUrl + "/emendamenti/modifica-stato", {
        method: "POST",
        headers: { "Content-Type": "application/json; charset=utf-8" },
        body: JSON.stringify(payload)
    });

    if (!response.ok) {
        throw new Error("Errore di rete (" + response.status + ")");
    }

    const esito = await response.json();
    if (esito && esito.message) {
        throw new Error(esito.message);
    }
    return esito;
}

// Mostra quanti emendamenti sono stati davvero aggiornati e, se ce ne sono, il motivo degli scarti.
function mostraEsitoCambioStatoEM(esito) {
    var aggiornati = (esito && esito.aggiornati) || 0;
    var saltati = (esito && esito.saltati) || 0;

    if (saltati === 0) {
        M.toast({
            html: `<span>${aggiornati} emendamenti aggiornati</span>`,
            classes: 'rounded',
            displayLength: 4000
        });
        return new Promise(resolve => setTimeout(resolve, 1500));
    }

    var dettagli = (esito.dettagli || []).join(', ');
    return swal({
        title: "Operazione completata",
        text: `${aggiornati} emendamenti aggiornati, ${saltati} non modificati.`
            + (dettagli ? ` Motivo: ${dettagli}` : ''),
        icon: "warning"
    });
}

async function CambioStatoMassivo(stato) {
    const listaEM = [...document.querySelectorAll('input[type="checkbox"][id^="chk_EM_"]:checked')]
        .map(cb => cb.id.replace('chk_EM_', ''));

    if (listaEM.length === 0) {
        ErrorAlert("Seleziona almeno un emendamento");
        return;
    }

    waiting(true);
    try {
        const esito = await inviaCambioStatoEM({
            Stato: stato,
            Lista: listaEM,
            AttoUId: $("#hdUIdAtto").val()
        });
        waiting(false);
        DeselectALLEM();
        await mostraEsitoCambioStatoEM(esito);
        location.reload();
    } catch (err) {
        waiting(false);
        console.log("error", err);
        ErrorAlert(err.message);
    }
}

function CambioStatoMassivoSoloIds(stato, lista) {
    return inviaCambioStatoEM({
        Stato: stato,
        Lista: lista,
        AttoUId: $("#hdUIdAtto").val()
    });
}

async function CambioStatoMassivoDASI(stato, descr) {
	waiting(true);
	var request = {};
	request.Lista = [];

    var selectedUid = [];
    const selectedCheckboxes = document.querySelectorAll('input[type="checkbox"][id^="chk_Atto_"]:checked');

    // Itera sui checkbox selezionati
    selectedCheckboxes.forEach(checkbox => {
	    // Trova la riga padre del checkbox
	    const row = checkbox.closest('tr');
        const displayColumn = row.querySelector('td:nth-child(2) .chip');

        if (displayColumn) {
            const displayId = displayColumn.getAttribute('data-id');
            selectedUid.push(displayId);
        }
    });

    selectedUid.forEach(uid => {
	    // Crea un oggetto per ogni atto
	    let attoData = {
		    uid: uid
	    };

	    // Aggiungi l'oggetto alla lista di dati da inviare
	    request.Lista.push(attoData);
    });

    let datiDaInviare = {};
    datiDaInviare.statoCheck = true;
    datiDaInviare.stato = stato;

    request.Dati = datiDaInviare;

    var url = baseUrl + '/dasi/salva-comando-massivo';

    const response = await fetch(url, {
	    method: 'POST',
	    headers: {
		    'Content-Type': 'application/json'
	    },
	    body: JSON.stringify(request)
    });

    if (!response.ok) {
	    waiting(false);
	    throw new Error('Network response was not ok');
    }

    waiting(false);

    try {
	    const errorData = await response.json();
	    if (errorData !== "OK") { waiting(false); ErrorAlert(errorData.message); return; }

    } catch (error) {
	    // ignored
    }

    M.toast({
	    html: `<span>Salva dati massivi completato con successo</span>`,
	    classes: 'rounded',
	    displayLength: 5000
    });

    setTimeout(function () {
	    location.reload();
    }, 1500);
}

async function CambioStatoMassivoDASISoloIds(stato, lista) {
	var request = {};
	request.Lista = [];

    lista.forEach(uid => {
	    // Crea un oggetto per ogni atto
	    let attoData = {
		    uid: uid
	    };

	    // Aggiungi l'oggetto alla lista di dati da inviare
	    request.Lista.push(attoData);
    });

    let datiDaInviare = {};
    datiDaInviare.statoCheck = true;
    datiDaInviare.stato = stato;

    request.Dati = datiDaInviare;

    var url = baseUrl + '/dasi/salva-comando-massivo';

    const response = await fetch(url, {
	    method: 'POST',
	    headers: {
		    'Content-Type': 'application/json'
	    },
	    body: JSON.stringify(request)
    });

    if (!response.ok) {
	    waiting(false);
	    throw new Error('Network response was not ok');
    }

    try {
	    const errorData = await response.json();
	    if (errorData !== "OK") { waiting(false); ErrorAlert(errorData.message); return; }

    } catch (error) {
	    // ignored
    }
}

async function IscrizioneASedutaMassivoDASISoloIds(uidSeduta, lista) {
    var request = {};
    request.UidSeduta = uidSeduta;
    request.Lista = lista;

    var url = baseUrl + '/dasi/iscrivi-seduta';

    const response = await fetch(url, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify(request)
    });

    if (!response.ok) {
        waiting(false);
        throw new Error('Network response was not ok');
    }

    // #1707: il client risponde 200 anche quando l'API rifiuta l'iscrizione, l'errore sta nel corpo
    let esito = null;
    try {
        esito = await response.json();
    } catch (error) {
        // ignored
    }
    if (esito && esito.message) {
        throw new Error(esito.message);
    }
}

function GetPersoneFromDB() {
    return new Promise(function(resolve, reject) {
        $.ajax({
            url: baseUrl + "/persone/all",
            type: "GET"
        }).done(function(result) {
            resolve(result);
        }).fail(function(err) {
            console.log("error", err);
            MostraErrore(err);
        });
    });
}

function GetPersonePerInviti(attoUId, tipo) {
    return new Promise(function(resolve, reject) {
        $.ajax({
            url: baseUrl + "/notifiche/destinatari?atto=" + attoUId + "&tipo=" + tipo,
            type: "GET"
        }).done(function(result) {
            resolve(result);
        }).fail(function(err) {
            console.log("error", err);
            MostraErrore(err);
        });
    });
}

function GetPersonePerInvitiDASI(tipo) {
    return new Promise(function(resolve, reject) {
        $.ajax({
            url: baseUrl + "/notifiche/destinatari-dasi?tipo=" + tipo,
            type: "GET"
        }).done(function(result) {
            resolve(result);
        }).fail(function(err) {
            console.log("error", err);
            MostraErrore(err);
        });
    });
}

//SEGRETERIA
function Ordina_EMTrattazione(attoUId) {
    $.ajax({
        url: baseUrl + "/emendamenti/ordina?id=" + attoUId,
        type: "GET",
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
        } else {
            swal({
                    title: "Ordinamento automatico",
                    text: "L'operazione di ordinamento automatico è stata effettuata correttamente",
                    icon: "success",
                    buttons: true,
                })
                .then((willDelete) => {
                    AggiornaVistaEM();
                });

        }
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function Proponenti_OnChange(tipo) {
    var pnlConsiglieri = $("#pnlProponentiConsiglieri");
    var pnlAssessori = $("#pnlProponentiAssessori");
    if (tipo == 1) {
        //CONSIGLIERI
        pnlAssessori.hide();
        pnlConsiglieri.show();
    } else if (tipo == 2) {
        pnlConsiglieri.hide();
        pnlAssessori.show();
    }
}

//EVENTI ATTI

async function GetArticoliAtto(attoUId) {
    var tableCommi = $("#tableCommi");
    var tableLettere = $("#tableLettere");
    tableCommi.empty();
    tableLettere.empty();
    tableCommi.append("<li class='collection-item'>Crea da un articolo</li>");
    tableLettere.append("<li class='collection-item'>Crea da un comma</li>");

    var articoli = await GetArticoli(attoUId);
    var table = $("#tableArticoli");
    table.empty();

    table.append('<li class="collection-item"><div>Nuovo articolo <button type="button" role="button" onclick="CreaArticolo(\'' +
        attoUId +
        '\')" class="secondary-content blue-text"><i class="material-icons">add</i></a></div></li>');

    $.each(articoli,
        function(index, item) {
            table.append('<li onclick="GetCommiArticolo(\'' +
                item.UIDArticolo +
                '\')" class="collection-item" uid="' +
                item.UIDArticolo +
                '"><div>' +
                item.Articolo +
                " " +
                '<button type="button" role="button" onclick="EliminaArticolo(\'' +
                item.UIDArticolo +
                '\')" class="secondary-content"><i class="material-icons red-text">delete</i></button>' +
                "</div></li>");
        });
}

async function GetCommiArticolo(articoloUId) {
        $("#tableArticoli").find("li").removeClass("active");
    $("#tableArticoli").find("li[uid='" + articoloUId + "']").addClass("active");

    var tableLettere = $("#tableLettere");
    tableLettere.empty();
    tableLettere.append("<li class='collection-item'>Crea da un comma</li>");
   
    var commi = await GetCommi(articoloUId, true);

    var table = $("#tableCommi");
    table.empty();

    table.append('<li class="collection-item"><div>Nuovo comma <button type="button" role="button" onclick="CreaComma(\'' +
        articoloUId +
        '\')" class="secondary-content blue-text"><i class="material-icons">add</i></button></div></li>');

    $.each(commi,
        function(index, item) {
            table.append('<li onclick="GetLettereComma(\'' +
                item.UIDComma +
                '\')" class="collection-item" uid="' +
                item.UIDComma +
                '"><div>' +
                item.Comma +
                " " +
                '<button type="button" role="button" onclick="EliminaComma(\'' +
                item.UIDComma +
                '\')" class="secondary-content"><i class="material-icons red-text">delete</i></button>' +
                "</div></li>");
        });
}

async function GetLettereComma(commaUId) {
    $("#tableCommi").find("li").removeClass("active");
    $("#tableCommi").find("li[uid='" + commaUId + "']").addClass("active");

    var lettere = await GetLettere(commaUId);
    var table = $("#tableLettere");
    table.empty();

    table.append('<li class="collection-item"><div>Nuova lettera <button type="button" role="button" onclick="CreaLettera(\'' +
        commaUId +
        '\')" class="secondary-content blue-text"><i class="material-icons">add</i></button></div></li>');

    $.each(lettere,
        function(index, item) {
            table.append("<li class='collection-item' uid='" +
                item.UIDLettera +
                "'><div>" +
                item.Lettera +
                " " +
                '<button type="button" role="button" onclick="EliminaLettera(\'' +
                item.UIDLettera +
                '\')" class="secondary-content"><i class="material-icons red-text">delete</i></button>' +
                "</div></li>");
        });
}

function CreaArticolo(attoUId) {

    swal("Inserisci articolo",
            {
                content: { element: "input", attributes: { placeholder: "1-5, 10, 22-34" } },
                buttons: { cancel: "Annulla", confirm: "Aggiungi" }
            })
        .then((value) => {
            if (value == null || value == "")
                return;

            $.ajax({
                url: baseUrl + "/atti/crea-articoli?id=" + attoUId + "&articoli=" + value,
                method: "GET"
            }).done(function(data) {
                if (data.message) {
                    swal({
                        title: "Errore",
                        text: data.message,
                        icon: "error"
                    });
                } else {
                    GetArticoliAtto(attoUId);
                }
            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        });
}

function CreaComma(articoloUId) {

    swal("Inserisci comma",
            {
                content: { element: "input", attributes: { placeholder: "1-5, 10, 22-34" } },
                buttons: { cancel: "Annulla", confirm: "Aggiungi" }
            })
        .then((value) => {
            if (value == null || value == "")
                return;

            $.ajax({
                url: baseUrl + "/atti/crea-commi?id=" + articoloUId + "&commi=" + value,
                method: "GET"
            }).done(function(data) {
                if (data.message) {
                    swal({
                        title: "Errore",
                        text: data.message,
                        icon: "error"
                    });
                } else {
                    GetCommiArticolo(articoloUId);
                }
            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        });
}

function CreaLettera(commaUId) {

    swal("Inserisci lettera",
            {
                content: { element: "input", attributes: { placeholder: "1-5, 10, 22-34" } },
                buttons: { cancel: "Annulla", confirm: "Aggiungi" }
            })
        .then((value) => {
            if (value == null || value == "")
                return;

            $.ajax({
                url: baseUrl + "/atti/crea-lettere?id=" + commaUId + "&lettere=" + value,
                method: "GET"
            }).done(function(data) {
                if (data.message) {
                    swal({
                        title: "Errore",
                        text: data.message,
                        icon: "error"
                    });
                } else {
                    GetLettereComma(commaUId);
                }
            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        });
}

function EliminaArticolo(articoloUId) {
    swal({
            title: "Sei sicuro?",
            text: "Verranno eliminati tutti i commi e le loro lettere associate",
            icon: "warning",
            buttons: true,
            dangerMode: true,
        })
        .then((willDelete) => {
            if (!willDelete) return;

            $.ajax({
                url: baseUrl + "/atti/elimina-articolo?id=" + articoloUId,
                method: "GET"
            }).done(function(data) {
                if (data.message) {
                    swal({
                        title: "Errore",
                        text: data.message,
                        icon: "error"
                    });
                } else {
                    GetArticoliAtto($("#Atto_UIDAtto").val());
                }
            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        });
}

function EliminaComma(commaUId) {
    swal({
            title: "Sei sicuro?",
            text: "Verranno eliminate anche tutte le lettere associate",
            icon: "warning",
            buttons: true,
            dangerMode: true,
        })
        .then((willDelete) => {
            if (!willDelete) return;

            $.ajax({
                url: baseUrl + "/atti/elimina-comma?id=" + commaUId,
                method: "GET"
            }).done(function(data) {
                if (data.message) {
                    swal({
                        title: "Errore",
                        text: data.message,
                        icon: "error"
                    });
                } else {
                    var uidArticoloAttivo = $("#tableArticoli").find("li.active").attr("uid");
                    GetCommiArticolo(uidArticoloAttivo);
                }
            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        });
}

function EliminaLettera(letteraUId) {
    swal({
            title: "Sei sicuro?",
            text: "Verrà eliminata la lettera selezionata",
            icon: "warning",
            buttons: true,
            dangerMode: true,
        })
        .then((willDelete) => {
            if (!willDelete) return;

            $.ajax({
                url: baseUrl + "/atti/elimina-lettera?id=" + letteraUId,
                method: "GET"
            }).done(function(data) {
                if (data.message) {
                    swal({
                        title: "Errore",
                        text: data.message,
                        icon: "error"
                    });
                } else {
                    var uidCommaAttivo = $("#tableCommi").find("li.active").attr("uid");
                    GetLettereComma(uidCommaAttivo);
                }
            }).fail(function(err) {
                console.log("error", err);
                MostraErrore(err);
            });
        });
}

function PubblicaFascicolo(attoUId, ordine) {
    var obj = {};
    obj.Id = attoUId;
    obj.Ordinamento = ordine;
    obj.ClientMode = 2;

    if (ordine == 1) {
        obj.Abilita = $("#chkAbilitaFascicoloPresentazione_" + attoUId)[0].checked;
    } else {
        obj.Abilita = $("#chkAbilitaFascicoloVotazione_" + attoUId)[0].checked;
    }

    $.ajax({
        url: baseUrl + "/atti/abilita-fascicolazione",
        type: "POST",
        data: JSON.stringify(obj),
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
        }
        if (obj.Abilita == true) {
            SuccessAlert("Fascicolo pubblicato");
        } else {
            SuccessAlert("Fascicolo rimosso dalla pubblicazione");
        }
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function BloccaODG(attoUId, blocca) {
    var obj = {};
    obj.Id = attoUId;
    obj.Blocco = blocca;

    $.ajax({
        url: baseUrl + "/atti/bloccoODG",
        type: "POST",
        data: JSON.stringify(obj),
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
            return;
        }
        if (blocca == 1) {
            SuccessAlert("Presentazione ordini del giorno bloccata");
        } else {
            SuccessAlert("Presentazione ordini del giorno abilitata");
        }
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function BloccaEM(attoUId) {
    var obj = {};
    obj.Id = attoUId;
    
    var blocco = $("#chkBloccoEM_" + attoUId).data("blocco");
    var new_blocco;
    if (blocco == true) {
        obj.Blocco = false;
        new_blocco = false;
    }else{
        obj.Blocco = true;
        new_blocco = true;
    }   

    $.ajax({
        url: baseUrl + "/atti/bloccoEM",
        type: "POST",
        data: JSON.stringify(obj),
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
        }
        
        if (new_blocco == true) {
            SuccessAlert("Presentazione emendamenti/subemendamenti bloccata");
        } else {
            SuccessAlert("Presentazione emendamenti/subemendamenti abilitata");
        }

        $("#chkBloccoEM_" + attoUId).data("blocco", new_blocco);
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function JollyODG(attoUId, jolly) {
    var obj = {};
    obj.Id = attoUId;
    obj.Jolly = jolly;

    $.ajax({
        url: baseUrl + "/atti/jollyODG",
        type: "POST",
        data: JSON.stringify(obj),
        contentType: "application/json; charset=utf-8",
        dataType: "json"
    }).done(function(data) {
        if (data.message) {
            swal({
                title: "Errore",
                text: data.message,
                icon: "error"
            });
            return;
        }
        if (jolly == 1) {
            SuccessAlert("Ordini del giorno: jolly abilitato");
        } else {
            SuccessAlert("Ordini del giorno: jolly disabilitato");
        }
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}


//NOTIFICHE

function GetDestinatariNotifica(notificaId) {
    console.log('notificaId', notificaId)
    var panel = $("#pnlDestinatariNotifica_" + notificaId);
    panel.empty();
    $.ajax({
        url: baseUrl + "/notifiche/" + notificaId + "/destinatari",
        type: "GET",
    }).done(function(data) {
        panel.append(data);
    }).fail(function(err) {
        console.log("error", err);
        MostraErrore(err);
    });
}

function GetFormattedDate(value) {
    var splitted_date_arr = value.split("(");
    var splitted_date = splitted_date_arr[splitted_date_arr.length - 1]
        .replace("/", "")
        .replace(";", "")
        .replace(")", "");
    var dateX = new Date(parseInt(splitted_date));
    var date = moment(dateX);
    return date.format("DD/MM/YYYY HH:mm");
}

function GetDate(value) {
    var splitted_date_arr = value.split("(");
    var splitted_date = splitted_date_arr[splitted_date_arr.length - 1]
        .replace("/", "")
        .replace(";", "")
        .replace(")", "");
    var dateX = new Date(parseInt(splitted_date));
    return moment(dateX);
}

function StampaUOLA(ctrl) {
        swal({
            title: "Formato stampa",
            text: "Scegli se stampare il testo originale o offuscato per motivi di privacy",
            buttons: {
                cancel: "Annulla",
                privacy: {
                    className: "purple white-text",
                    text: "PRIVACY",
                    value: "privacy"
                },
                confirm: {
                    className: "blue white-text",
                    text: "ORIGINALE",
                    value: "default"
                }
            },
            icon: "info"
        }).then(function(value) {
            if (value == "default") {
                //redirect default
                window.open($(ctrl).data("url"), '_blank');
            } else if (value == "privacy") {
                //redirect to privacy print mode
                window.open($(ctrl).data("url-privacy"), '_blank');
            }
        });
    }
    
    function StampaReportRapido(ctrl) {
        var url = $(ctrl).data("url");
        $.ajax({
            url: url,
            type: "GET",
            contentType: "application/json; charset=utf-8",
            beforeSend: function() {
                console.log("RICHIESTA INVIATA");
                waiting(true, "Elaborazione in corso...");
            },
            success: function (response) {
                console.log("Risposta ricevuta", response);
                ApriFileGenerato(response);
            },
            error: function(xhr, status, error) {
                console.error("Errore nella richiesta: " + status + ". Motivo: " + error);
                waiting(false);
            },
            complete: function() {
                console.log("Chiamata completata");
                waiting(false);
            }
        });
    }

// #1674, #1700: in errore le action che generano un file rispondono 200 con { message } al posto
// dell'url, e aprirlo senza guardare portava su "[object Object]". Restituisce false in errore,
// cosi' chi chiama puo' lasciare aperta la modale.
function ApriFileGenerato(response) {
    if (response && response.message) {
        waiting(false);
        ErrorAlert(response.message);
        return false;
    }

    var a = document.createElement("a");
    a.href = response;
    a.target = '_blank';
    document.body.appendChild(a);
    a.click();
    a.remove();
    return true;
}

// NOTIFICATION SWEETALERT.JS

function SuccessModal(message, ctrl) {
    swal({
        title: "Bel lavoro!",
        text: message,
        icon: "success",
        button: "OK"
    }).then((value) => {
        $(ctrl).modal("close");
    });
}

function SuccessAlert(message) {
    swal({
        title: "Bel lavoro!",
        text: message,
        icon: "success",
        button: "OK"
    });
}

function SuccessAlert(message, url) {
    swal({
        title: "Bel lavoro!",
        text: message,
        icon: "success",
        button: "OK"
    }).then((value) => {
        if (value == null || value == "")
            return;
        go(url);
    });
}

function ErrorAlert(message) {
    swal({
        title: "Errore",
        text: message,
        icon: "error",
        button: "Ok"
    });
}

// Errore imprevisto: all'utente il messaggio generico, il dettaglio tecnico in console.
// Il motivo arriva in forme diverse a seconda del chiamante: jqXHR dai .fail() di $.ajax,
// ErrorResponse gia' deserializzato dai pannelli filtri che usano fetch, Error dai catch.
// Prima veniva letto solo statusText e finiva a video come "Motivo: undefined"; adesso il
// messaggio vero resta in console, dove serve a noi, e non arriva addosso a chi usa il
// portale (sono testi in inglese, quando non nomi di tabelle e colonne).
function MostraErrore(ex) {
    var motivo = "";
    if (typeof ex === "string") {
        motivo = ex;
    } else if (ex) {
        if (ex.responseJSON && ex.responseJSON.message) {
            motivo = ex.responseJSON.message;
        } else if (ex.message) {
            motivo = ex.message;
        } else if (ex.statusText) {
            motivo = ex.statusText;
        }
    }

    console.error("MostraErrore:", motivo || "(nessun motivo)", ex);

    swal({
        title: "Errore",
        text: MESSAGGIO_ERRORE_500,
        icon: "error",
        button: "Ok"
    });
}

function s2ab(s) {
    var buf = new ArrayBuffer(s.length);
    var view = new Uint8Array(buf);
    for (var i = 0; i != s.length; ++i) view[i] = s.charCodeAt(i) & 0xFF;
    return buf;
}

$.fn.serializeObject = function() {
    var o = {};
    var a = this.serializeArray();
    $.each(a,
        function() {
            if (o[this.name] !== undefined) {
                if (!o[this.name].push) {
                    o[this.name] = [o[this.name]];
                }
                o[this.name].push(this.value || "");
            } else {
                o[this.name] = this.value || "";
            }
        });
    return o;
};

function removeA(arr) {
    var what, a = arguments, L = a.length, ax;
    while (L > 1 && arr.length) {
        what = a[--L];
        while ((ax= arr.indexOf(what)) !== -1) {
            arr.splice(ax, 1);
        }
    }
    return arr;
}

function formatDateToISO(dateStr) {
  var parts = dateStr.split('/');
  return `${parts[2]}-${('0' + parts[1]).slice(-2)}-${('0' + parts[0]).slice(-2)}`;
}

function handleDateValue(currentValue) {
	 if (!currentValue) {
    return { date1: '', date2: '' };
  }
  var dates = currentValue.split(',');
  if (dates.length === 1) {
    return { date1: formatDateToISO(dates[0]), date2: '' };
  } else if (dates.length === 2) {
    return { date1: formatDateToISO(dates[0]), date2: formatDateToISO(dates[1]) };
  }
  return { date1: '', date2: '' };
}

// Verifica se il valore è nel formato /Date(XXXXXXXXXXXX)/
// #1712 - Prima del 01/01/1970 UTC i millisecondi sono negativi: senza il "-" la griglia mostrava il valore grezzo.
		const dateRegex = /\/Date\((-?\d+)(?:[+-]\d{4})?\)\//;

const formatDate = (data) => {
			const match = data.match(dateRegex);
			if (match) {
				const timestamp = parseInt(match[1], 10);
				const date = new Date(timestamp);
				const day = String(date.getDate()).padStart(2, '0');
				const month = String(date.getMonth() + 1).padStart(2, '0'); // Mesi da 0 a 11
				const year = date.getFullYear();
				return `${day}/${month}/${year}`;
			}
			return '';
		};

const formatDateISO = (data) => {
			const match = data.match(dateRegex);
			if (match) {
				const timestamp = parseInt(match[1], 10);
				const date = new Date(timestamp);
				const day = String(date.getDate()).padStart(2, '0');
				const month = String(date.getMonth() + 1).padStart(2, '0'); // Mesi da 0 a 11
				const year = date.getFullYear();
				return `${year}-${month}-${day}`;
			}
			return '';
		};

function SetDate(controlId, value){
    document.getElementById(controlId).value = value;
}
