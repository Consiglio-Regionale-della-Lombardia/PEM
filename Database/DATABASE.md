# Portale PEM-DASI - Presentazione Emendamenti e Digitalizzazione Atti di Sindacato ispettivo e d'Indirizzo
# Struttura del database

Qui di seguito elenchiamo gli oggetti contenuti nel database del Portale PEM-DASI. 
Il legame tra questi oggetti è visibile nel diagramma entità-relazioni in calce al presente documento, fermo al 2021.

## Contenuti

- [Tabelle proprietarie](#tabelle_proprietarie)
- [Tabelle replicate](#tabelle_replicate)
- [Viste](#viste)
- [Funzioni](#funzioni)
- [Stored procedure](#stored_procedure)
- [Script di aggiornamento](#script_di_aggiornamento)
- [Diagramma Entità-Relazioni](#diagramma_entita-relazioni)


## Tabelle_proprietarie

#### ARTICOLI
Tabella per la gestione degli articoli contenuti in un ATTO (progetto di legge – PDL)

##### Campi
UIDArticolo: Guid

UIDAtto: Guid

Articolo: String

RubricaArticolo: String

TestoArticolo: String

Ordine: Int32 //campo utilizzato per ordinare gli articoli all’interno dell’atto

#### ATTI
Tabella per la gestione degli ATTI su cui presentare emendamenti (Progetti di legge)

##### Campi
UIDAtto: Guid

NAtto: String //Numero dell’atto

IDTipoAtto: Int32 //Tipo di atto. Nell’attuale versione vengono gestiti solo i Progetti di legge (PDL)

Oggetto: String

Note: String

Path_Testo_Atto: String //percorso per scaricare il testo completo dell’atto in formato pdf

UIDSeduta: Guid //riferimento alla seduta d’Aula in cui verrà trattato l’atto

Data_apertura: DateTime //Data a partire dalla quale sarà possibile inserire emendamenti

Data_chiusura: DateTime //Data di chiusura dell’atto che blocca l’inserimento/firma degli emendamenti

VIS_Mis_Prog: Boolean //Indica se l’atto è di tipo finanziario. Il format dell’emendamento darà la possibilità di selezionare Missioni e Programmi

UIDAssessoreRiferimento: Guid

Notifica_deposito_differita: Boolean //Se true, la mail contenente la ricevuta di consegna di un emendamento verrà generata in differita tramite il modulo Gestione Stampe

OrdinePresentazione: Boolean //abilita per tutti gli utenti la visibilità del fascicolo degli emendamenti in ordine di presentazione

OrdineVotazione: Boolean //abilita per tutti gli utenti la visibilità del fascicolo degli emendamenti in ordine di votazione

Priorità: Int32 //campo utilizzato per visualizzare gli atti in ordine di discussione, all’interno della seduta

DataCreazione: DateTime 

UIDPersonaCreazione: Guid

DataModifica: DateTime

UIDPersonaModifica: Guid

Eliminato: Boolean

LinkFascicoloVotazione: String

DataCreazioneVotazione: DateTime //memorizza la data/ora in cui è stato pubblicato il fascicolo in ordine di votazione

DataUltimaModificaEM: DateTime //memorizza la data/ora in cui è avvenuta l’ultima modifica su un emendamento (es. aggiunta o ritiro di una firma)

BloccoODG: bit //Viene messo a true alla fine della discussione generale di un atto e provoca il blocco della presentazione degli ODG riferiti a quell'atto
 
Jolly: bit //Viene messo a true per consentire il deposito illimitato di ODG sull'atto
 
Emendabile: bit //indica che l'atto inserito è emendabile e attiva le funzionalità per il deposito degli emendamenti sull'atto
 
Fascicoli_Da_Aggiornare: bit //indica che dopo la pubblicazione del fascicolo degli emendamenti (in ordine di votazione presentazione) sono intervenute delle modifiche sugli emendamenti e quindi è necessario rigenerare il fascicolo

#### ATTI_DASI
Tabella per la gestione degli ATTI di indirizzo e di sindacato ispettivo

##### Campi
UIDAtto: uniqueidentifier 
 
Tipo: int //id del tipo di atto (MOZ, IQT, ODG, ITL, ITR)
 
TipoMOZ: int //specifico tipo di mozione (ordinaria, sfiducia, censura)
 
Progressivo: int  //ordine di inserimento di un emendamento riferito al singolo gruppo politico
 
Etichetta: varchar(255) //descrizione univoca dell'atto
 
NAtto: varchar(max) //numero crittografato dell'atto
 
NAtto_search: int //numero dell'atto ai fini della ricerca
 
Oggetto: varchar(max) //oggetto dell'atto
 
Oggetto_Modificato: varchar(max) //oggetto modificato dell'atto
 
Premesse: varchar(max) //premesse dell'atto
 
Premesse_Modificato: varchar(max) //premesse eventualmente modificate ai fini privacy
 
TipoRichiesta: int //tipo di richiesta (INVITA IMPEGNA ECC) - campo non utilizzato in quanto il valore è stato inserito nel campo testo della richiesta
 
TipoRichiestaDestinatario: int //identificativo del destinatario della richiesta - campo non utilizzato in quanto il valore è stato inserito nel campo testo della richiesta
 
Richiesta: varchar(max) //richiesta effettuata dal proponente dell'atto
 
Richiesta_Modificata: varchar(max) //richiesta eventualmente modificata ai fini privacy
 
DataCreazione: datetime 
 
UIDPersonaCreazione: uniqueidentifier 
 
idRuoloCreazione: int 
 
DataModifica: datetime 
 
UIDPersonaModifica: uniqueidentifier 

DataPresentazione: varchar(255) 
 
DataPresentazione_MOZ: varchar(255) //Data di presentazione dell'atto mozione
 
DataPresentazione_MOZ_URGENTE: varchar(255) //Data della richiesta di urgenza effettuata dal capogruppo
 
DataPresentazione_MOZ_ABBINATA: varchar(255) //Data della richiesta di abbinamento ad altra mozione effettuata dal capogruppo
 
UIDPersonaPresentazione: uniqueidentifier //identificativo di chi deposita l'att0
 
DataRichiestaIscrizioneSeduta: varchar(255) //data indicata dal presentatore/capogruppo per la trattazione in Aula
 
UIDPersonaRichiestaIscrizione: uniqueidentifier //identificativo della persona che richiede l'iscrizione
 
UIDPersonaProponente: uniqueidentifier //identificativo del propoenente dell'atto
 
UIDPersonaPrimaFirma: uniqueidentifier //identificativo del primo firmatario
 
DataPrimaFirma: datetime //data della prima firma effettuata sull'atto
 
Proietta: bit //bit che indica che l'atto è in proiezione - campo non utilizzato in quanto la funzionalità non è stata sviluppata sugli atti di indirizzo e s.i.
 
DataProietta: datetime //data che indica il momento in cui l'atto è in proiezione - campo non utilizzato in quanto la funzionalità non è stata sviluppata sugli atti di indirizzo e s.i.
 
UIDPersonaProietta: uniqueidentifier //identificativo di colui che proietta l'atto - campo non utilizzato in quanto la funzionalità non è stata sviluppata sugli atti di indirizzo e s.i.
 
DataRitiro: datetime //data relativa all'eventuale ritiro dell'atto
 
UIDPersonaRitiro: uniqueidentifier //identificativo di chi ha ritirato l'atto
 
Hash: varchar(max) //codice di sicurezza per la verifica della crittografia
 
IDTipo_Risposta: int //tipo di risposta per gli atti che lo richiedono
 
OrdineVisualizzazione: int //campo per ordinare gli atti in ordine di presentazione
 
PATH_AllegatoGenerico: varchar(max) //percorso dell'allegato generico
 
Note_Pubbliche: varchar(max) //campo contenente eventuali note visibili a tutti
 
Note_Private: varchar(max) //campo contenente eventuali note visibili solo al ruolo Segreteria dell'Assemblea e Ads
 
IDStato: int //stato dell'atto
 
IDStato_Motivazione: int //tipologia specifica di chiusura di un atto (decaduto, ritirato, iter concluso, ecc)
 
Firma_su_invito: bit //atto che può essere firmato solo se invitati - campo non utilizzato in quanto la funzionalità non è stata sviluppata sugli atti di indirizzo e s.i. ma è stata ereditata da PEM
 
UID_QRCode: uniqueidentifier //identificativo per il QRCode che viene stampato sull'atto
 
AreaPolitica: int //Area politica dell'atto
 
id_gruppo: int //identificativo del gruppo politico a cui appartiene il proponente dell'atto
 
Eliminato: bit //identifica un atto eliminato (eliminazione logica)
 
UIDPersonaElimina: uniqueidentifier //identificativo della persona che ha effettuato l'eliminazione logica dell'atto
 
DataElimina: datetime //data in cui è stato eliminato l'atto
 
chkf: varchar(255) //campo contentente un valore di sicurezza per il controllo della regolatità dell'atto
 
Timestamp: datetime //marca temporale dell'atto
 
Atto_Certificato: varchar(max) //testo dell'atto (composto da premesse+richieste) depositato, certificato tramite crittografia (immodificabile)
 
Legislatura: int //identificativo della legislatura a cui si riferisce l'atto
 
UIDSeduta: uniqueidentifier //identificativo della seduta a cui è stato iscritto l'atto (per gli atti che si iscrivono in seduta)
 
DataIscrizioneSeduta: datetime //data in cui l'atto è stato iscritto in seduta
 
UIDPersonaIscrizioneSeduta: uniqueidentifier //identificativo della persona che ha iscritto l'atto in seduta
 
UID_MOZ_Abbinata: uniqueidentifier //identificativo delle mozione a cui viene abbinato l'atto (mozione abbinata)
 
UID_Atto_ODG: uniqueidentifier //identificativo dell'atto/argomento sul quale è stato depositato l'odg (chiave esterna alla tabella ATTI)
 
Non_Passaggio_In_Esame: bit //se true indica che l'atto (ODG) è di non passaggio alla votazione degli articoli
 
Inviato_Al_Protocollo: bit //indica se è già stata inoltrata la richiesta di protocollazione dell'atto
 
DataInvioAlProtocollo: datetime //data della richiesta di protocollazione

Protocollo: varchar(150) //numero di protocollo dell'atto: la protocollazione EDMA vi copia il numero pratica (EDMA_NumeroPratica), per gli atti precedenti viene inserito a mano dalla segreteria

Ritardo: int //giorni di ritardo nella risposta, scritti solo dal job CalcoloRitardoAttoJob (default 0). Per gli atti non eliminati negli stati presentato, in trattazione e completato vale la differenza in giorni fra DataAnnunzio e la data della prima risposta non eliminata, o la data del calcolo se la risposta manca, meno 20, con minimo 0; gli atti senza DataAnnunzio non vengono aggiornati

NascondiGruppo: bit //se true il gruppo politico non compare nell'intestazione del testo dell'atto (default 0)

EDMA_IdPratica: varchar(50) //id EDMA del FascicoloPratica creato per l'atto (integrazione EDMA)

EDMA_NumeroPratica: varchar(100) //numero pratica restituito da EDMA dopo la creazione; a protocollazione completata viene copiato nel campo Protocollo

EDMA_IdDocumento: varchar(50) //id EDMA del DocumentoFile che contiene il pdf principale dell'atto

EDMA_IdAllegatoGenerico: varchar(50) //id EDMA del DocumentoFile figlio creato per l'eventuale allegato dell'atto

EDMA_IdProtocollo: varchar(50) //id della scheda di protocollo restituito da EDMA

EDMA_Segnatura: varchar(100) //segnatura di protocollo nel formato AOO.AAAA.0000000 restituita da EDMA; se è valorizzata l'atto risulta già protocollato

EDMA_TentativiInvio: int //numero di tentativi di protocollazione non riusciti (default 0)

EDMA_UltimoErrore: nvarchar(max) //testo dell'ultimo errore EDMA, con il passo del flusso in cui si è fermato; viene azzerato quando la protocollazione riesce

EDMA_DataUltimoTentativo: datetime //data e ora dell'ultimo tentativo verso EDMA (riuscito o fallito)
 
#### ATTI_DASI_CONTATORI
Tabella che mappa la codifica da dare a ogni tipologia di atto quando viene depositato (i contatori andranno ripristinati all'avvio di legislatura)

##### Campi
Id: int //identificativo univoco del record

Tipo: int //tipo di atto (MOZ, IQT, ODG, ITL, ITR)

Risposta: int //tipo di risposta dell'atto (scritta, orale, in commissione)

Contatore: int //progressivo da aggiungere alla codifica iniziale dello specifico tipo di atto (da azzerare a inizio legislatura)

Inizio: int //codifica iniziale relativa allo specifico tipo di atto/risposta

Fine: int //limite superiore della specifica codifica

#### ATTI_SOGGETTI_INTERROGATI
Tabella per mappare tutti i soggetti interrogati (attualmente non implementata, si è deciso di lasciate la scelta libera)

##### Campi
Uid: uniqueidentifier

UIDAtto: uniqueidentifier

id_carica: int

DataCreazione: datetime

#### ATTI_RELATORI
Tabella che mette in relazione un atto a uno o più consiglieri individuati come relatori

##### Campi
UIDAtto: Guid

UIDPersona: Guid

sycReplica: Guid //campo di servizio utilizzato per replicare in real-time i dati tra db di produzione e db di backup

#### COMMI
Tabella per la gestione dei commi contenuti negli ARTICOLI di un ATTO (progetto di legge – PDL)

##### Campi
UIDComma: Guid

UIDAtto: Guid

UIDArticolo: Guid

Comma: String

TestoComma: String

Ordine: Int32 //campo utilizzato per visualizzare nell’ordine corretto i commi all’interno dell’articolo

#### EM
Tabella per la gestione degli EMENDAMENTI/SUBEMENDAMENTI

##### Campi
UIDEM: Guid //Identificativo univoco dell’em/subem

Progressivo: Int32 //ordine di inserimento di un emendamento riferito al singolo gruppo politico

UIDAtto: Guid

N_EM: String //Numero assegnato dal sistema all’emendamento al momento del deposito. Campo crittografato e immodificabile

Id_gruppo: Int32 //id del gruppo relativo al consigliere che presenta l’emendamento

Rif_UIDEM: Guid //riferimento a un emendamento nel caso il record inserito sia relativo a un subemendamento

N_SUBEM: String //Numero assegnato dal sistema a un subemendamento al momento del deposito. Campo crittografato e immodificabile

SubProgressivo: Int32 //ordine di inserimento di un subemendamento riferito al singolo gruppo politico

UIDPersonaProponente: Guid

UIDPersonaProponenteOLD: Guid //Memorizza il vecchio proponente per gestire la funzione “Fatto proprio”

DataCreazione: DateTime

UIDPersonaCreazione: Guid

idRuoloCreazione: Int32 //Ruolo della persona che ha inserito l’emendamento

DataModifica: DateTime

UIDPersonaModifica: Guid

DataDeposito: String //Data di deposito assegnata dal sistema al momento del deposito si un emendamento/subemendamento. Campo crittografato e immodificabile

UIDPersonaPrimaFirma: Guid //Identificativo del primo firmatario ovvero del proponente del em/subem

DataPrimaFirma: DateTime

UIDPersonaDeposito: Guid

Proietta: Boolean //se true, l’emendamento è attualmente proiettato tramite la funzionalità proietta

DataProietta: DateTime

UIDPersonaProietta: Guid

DataRitiro: DateTime

UIDPersonaRitiro: Guid

Hash: String //codice di controllo utilizzato per decrittografare l’emendamento/subemendamento depositato

IDTipo_EM: Int32 //Tipo di em: aggiuntivo, soppressivo, modificativo, ecc

IDParte: Int32 //Parte emendata: titolo, capo, articolo,…

NTitolo: String //Riferimento alla parte emendata

NCapo: String //Riferimento alla parte emendata

UIDArticolo: Guid //Riferimento alla parte emendata

UIDComma: Guid //Riferimento alla parte emendata

UIDLettera: Guid //Riferimento alla parte emendata

NLettera: String //Riferimento alla parte emendata. Le lettere nella prima versione di PEM erano gestite come campo testo. Nella versione successiva sono state codificate in modo di permetterne la selezione dopo aver selezionato un comma.

NNumero: String //Riferimento alla parte emendata

NMissione: Int32 //Riferimento alla parte emendata

NProgramma: Int32 //Riferimento alla parte emendata

NTitoloB: Int32 //Riferimento alla parte emendata

OrdinePresentazione: Int32 //memorizza la posizione all’interno del fascicolo in ordine di presentazione in cui posizionare l’emendamento/subem

OrdineVotazione: Int32 //memorizza la posizione all’interno del fascicolo in ordine di votazione in cui posizionare l’emendamento/subem

TestoEM_originale: String //Testo dell’em/subem in chiaro

EM_Certificato: String //Testo dell’em/subem crittografato e immodificabile

TestoREL_originale: String //Testo della relazione illustrativa associata ad un em/subem in chiaro

PATH_AllegatoGenerico: String

PATH_AllegatoTecnico: String

EffettiFinanziari: Int32

NOTE_EM: String

NOTE_Griglia: String //Note riservate all’ufficio segreteria dell’assemblea

IDStato: Int32

Firma_su_invito: Boolean //Indica se l’em/subem può essere firmato da altri consiglieri solo se invitati

TestoEM_Modificabile: String //Memorizza il testo dell’emendamento modificato durante la discussione in Aula

UID_QRCode: Guid //permette di accedere all’emendamento/subemendamento utilizzando il QRCode
 
AreaPolitica: Int32 //Area politica del gruppo che ha presentato l’em/subem: maggioranza, minoranza, misto, ecc

Eliminato: Boolean

UIDPersonaElimina: Guid

DataElimina: DateTime

chkf: String //campo utilizzato per verificare che il numero delle firme non sia stato alterato

chkem: Int32 //codice di controllo dell’emendamento 

Timestamp: DateTime //Data-ora di presentazione dell’em/subem

Colore: String //Colore dell’emendamento, utilizzato per gestire la funzione “Uguali tra loro”

Tags: varchar(max) //memorizza i #tags dell'emendamento

NascondiGruppo: bit //se true il gruppo politico del proponente non compare nell'intestazione dell'EM/SUBEM, a video e nel pdf (default 0)

#### FILTRI
Tabella dei filtri salvati dagli utenti nei riepiloghi dei moduli PEM e DASI: criteri di ricerca, colonne e ordinamento della griglia. La colonna `Modulo` indica il modulo a cui appartiene il filtro.

##### Campi
Id: Guid //chiave primaria del record

UId_persona: Guid //utente proprietario del filtro

DataCreazione: DateTime //data/ora di salvataggio

Nome: varchar(100) //nome del filtro mostrato in interfaccia

Filtri: varchar(max) //payload JSON delle chip filtro applicate

Preferito: bit //se true il filtro compare anche come chip sopra la griglia, oltre che nell'elenco dei filtri salvati. Nel modulo DASI la casella "Preferito" è visibile solo ad Amministratore PEM e Segreteria dell'Assemblea (anche in sola lettura); per gli altri utenti e nel modulo PEM il client salva sempre true

Colonne: varchar(max) //payload JSON delle colonne visibili (configurazione griglia)

DettagliOrdinamento: varchar(max) //payload JSON dell'ordinamento multi-colonna

Modulo: tinyint //modulo del filtro secondo ModuloEnum (1 = PEM, 2 = DASI); il default 2 assegna al modulo DASI i filtri salvati prima dell'aggiunta della colonna

#### FIRME
Tabella per la gestione delle FIRME degli EMENDAMENTI/SUBEMENDAMENTI

##### Campi
UIDEM: Guid

UID_persona: Guid

FirmaCert: String //Firma certificata e immodificabile

Data_firma: String //Data assegnata dal sistema al momento della firma di un emendamento/subemendamento. Campo crittografato e immodificabile

Data_ritirofirma: String //Data assegnata dal sistema al momento del ritiro di una firma da emendamento/subemendamento. Campo crittografato e immodificabile

id_AreaPolitica: Int32 //area politica (maggioranza, minoranza, misto, ecc) a cui appartiene il consigliere firmatario

Timestamp: DateTime //data in cui è avvenuta l’operazione sulla firma

ufficio: Boolean //indica che l’em/subem è stato firmato dal Dirigente del Servizio Segreteria dell’Assemblea

#### ATTI_FIRME
Tabella per la gestione delle FIRME degli ATTI DI INDIRIZZO E SINDACATO ISPETTIVO

##### Campi
UIDAtto: uniqueidentifier

UID_persona: uniqueidentifier

FirmaCert: varchar(max) //Firma certificata e immodificabile

Data_firma: varchar(255) //Data assegnata dal sistema al momento della firma di un atto. Campo crittografato e immodificabile

Data_ritirofirma: varchar(255) //Data assegnata dal sistema al momento del ritiro di una firma da un atto. Campo crittografato e immodificabile

id_AreaPolitica: int //area politica (maggioranza, minoranza, misto, ecc) a cui appartiene il consigliere firmatario

Timestamp: datetime //data in cui è avvenuta l’operazione sulla firma

ufficio: bit //indica che l’em/subem è stato firmato dal Dirigente del Servizio Segreteria dell’Assemblea

PrimoFirmatario: bit //indica che la firma appartiene al primo firmatario

id_gruppo: int //identifica il gruppo del firmatario dell'atto

Valida: bit //indica che la firma è valida

Capogruppo: bit //indica che la firma è di un capogruppo

#### LETTERE
Tabella per la gestione delle lettere contenute nei COMMI degli ARTICOLI di un ATTO

##### Campi
UIDLettera: Guid

UIDComma: Guid

Lettera: String

TestoLettera: String

Ordine: Int32

#### MISSIONI
Tabella per la gestione delle MISSIONI di un ATTO

##### Campi
UIDMissione: Guid
 
NMissione: Int32
 
DAL: DateTime
 
AL: DateTime
 
Descrizione: String
 
Ordine: Int32

#### PARTE_LR
Tabella per la gestione delle parti riferite ad altre leggi presenti nei progetti di legge modificativi di leggi regionali vigenti (attualmente non implementata)

##### Campi
UIDParte_LR: uniqueidentifier

UIDLettera: uniqueidentifier

RifParte_LR varchar(250)

Parte_LR varchar(50)

TestoParte_LR varchar(max)

Ordine int

#### NOTIFICHE
Tabella per la gestione degli INVITI alla FIRMA di un EM/SUBEM

##### Campi
UIDNotifica: Int64

DataCreazione: DateTime

UIDEM: Guid

UIDAtto: Guid

IDTipo: Int32

Mittente: Guid

RuoloMittente: Int32

Messaggio: String

DataScadenza: DateTime

SyncGuid: Guid //campo Tecnico per la sincronizzazione in realtime del database di produzione con il database di backup

IdGruppo: Int32

Chiuso: Boolean

DataChiusura: DateTime

BLOCCO_INVITI: Guid //campo utilizzato per la gestione di blocchi di inviti: inviti che vengono accorpati in un unico messaggio email

#### NOTIFICHE_DESTINATARI
Tabella per mette in relazione un INVITO con l’elenco dei suoi DESTINATARI

##### Campi
UID: Guid

UIDNotifica: Int64

UIDPersona: Guid

Visto: Boolean

DataVisto: DateTime

Chiuso: Boolean

DataChiusura: DateTime

IdGruppo: Int32

#### PARTI_TESTO
Tabella di supporto per la memorizzazione della PARTE del progetto di legge da emendare (Titolo, Capo, Articolo, ecc)

##### Campi
IDParte: Int32

Parte: String

Ordine: Int32 //campo utilizzato dalla procedura di ordinamento automatico degli emendamenti per la creazione del fascicolo in ordine di votazione

Passo: Int32 //campo utilizzato dalla procedura di ordinamento automatico degli emendamenti per la creazione del fascicolo in ordine di votazione

#### PINS
Tabella che memorizza i PIN assegnati ai consiglieri/assessori

##### Campi
UIDPIN: Guid

UID_persona: Guid

PIN: String

Dal: DateTime

Al: DateTime

FIRMA_e_DEPOSITO: Boolean

RichiediModificaPIN: Boolean

#### PINS_NoCons
Tabella che memorizza i PIN assegnati al personale dei Gruppi politici e validi solo per il deposito (la tabella ha la stessa struttura della tabella PINS per poter eseguire una union e avere una vista unica di tutti i pin)

##### Campi
UIDPIN: Guid

UID_persona: Guid

PIN: String

Dal: DateTime

Al: DateTime

FIRMA_e_DEPOSITO: Boolean

RichiediModificaPIN: Boolean

#### REPORTS
Tabella dei report salvati dagli utenti del modulo DASI: criteri di ricerca, colonne, ordinamento, impaginazione e formato del file da produrre

##### Campi
Id: uniqueidentifier //chiave primaria del record

UId_persona: uniqueidentifier //utente proprietario del report

DataCreazione: datetime //data/ora di salvataggio

Nome: varchar(255) //nome del report; salvare con un nome già usato dallo stesso utente aggiorna il report esistente

Filtri: varchar(max) //payload JSON dei filtri applicati

TipoCopertina: varchar(50) //identificativo del template di copertina (tabella TEMPLATES); se il valore non è un identificativo il report esce senza copertina (default 0)

TipoVisualizzazione: int //impaginazione degli atti: 1 = griglia, 2 = card, 3 = template

TipoVisualizzazione_Card_Template: varchar(50) //identificativo del template (tabella TEMPLATES) usato quando TipoVisualizzazione vale 3

FormatoEsportazione: int //formato del file prodotto: 1 = Word, 2 = PDF, 3 = Excel, 4 = Excel situazione, 5 = Excel commissioni

Colonne: varchar(max) //payload JSON delle colonne esposte

DettagliOrdinamento: varchar(max) //payload JSON dell'ordinamento multi-colonna

FileSeparati: bit //solo per i report in Word: se true si produce un file per ogni atto, raccolti in un unico ZIP, invece del documento riepilogativo (default 0)

#### RUOLI
Tabella di supporto per la memorizzazione dei ruoli da assegnare agli utenti dell’applicazione (Consigliere, Responsabile di segreteria politica, Assessore, Amministratore, ecc)

##### Campi
IDruolo: Int32

Ruolo: String

Priorita: Int32

ADGroup: String //Mappa il ruolo con il Gruppo Active Directory che gestisce i permessi nell’applicazione

Ruolo_di_Giunta: Boolean

#### RUOLI_UTENTE
Tabella che mette in relazione ogni UTENTE dell’applicazione a uno o più RUOLI

##### Campi
UID_ruolo_utente: Guid

UID_persona: Guid

IDruolo: Int32

#### SEDUTE
Tabella per la gestione delle SEDUTE d’Aula in cui vengono trattati i PDL e votati gli EM/SUBEM e per le sedute dedicate agli atti di indirizzo e di sindacato isperrico

##### Campi
UIDSeduta: Guid

Data_seduta: DateTime

Data_apertura: DateTime //Data-ora che indica il momento in cui la seduta è aperta per l’inserimento degli em/subem

Data_effettiva_inizio: DateTime

Data_effettiva_fine: DateTime

IDOrgano: Int32 //Campo non utilizzato. Previsto per poter estendere PEM alla gestione degli emendamenti presentati in commissione

Scadenza_presentazione: DateTime //Data-ora che memorizza il termine di presentazione degli emendamenti. Dopo questo orario gli emendamenti saranno marcati come “Presentato fuori termine”
	
DataScadenzaPresentazioneIQT: DateTime //Data-ora che memorizza il termine di presentazione delle IQT. Dopo questo orario le IQT saranno marcatr come “Presentate fuori termine”

DataScadenzaPresentazioneMOZ: DateTime //Data-ora che memorizza il termine di presentazione delle MOZ ordinarie. Dopo questo orario le MOZ saranno marcate come “Presentate fuori termine”

DataScadenzaPresentazioneMOZA: DateTime //Data-ora che memorizza il termine di presentazione delle MOZ urgenti. Dopo questo orario gli le MOZ saranno marcate come “Richiesta di abbinamento fuori termine”

DataScadenzaPresentazioneMOZU: DateTime //Data-ora che memorizza il termine di presentazione delle MOZ urgenti. Dopo questo orario gli le MOZ saranno marcate come “Richiesta d'urgenza fuori termine”

DataScadenzaPresentazioneODG: DateTime //Data-ora che memorizza il termine di presentazione degli ODG. Dopo questo orario gli ODG saranno marcati come “Presentato fuori termine”

id_legislatura: Int32

Intervalli: String //Campo di testo per memorizzare eventuali intervalli avvenuti durante una seduta

UIDPersonaModifica: Guid

DataModifica: DateTime

Eliminato: Boolean

Riservato_DASI: bit //Se true indica che la seduta è dedicata agli atti d'indirizzo e di sindacato ispettivo

#### STAMPE
Tabella per la gestione differita delle STAMPE (utilizzata dal modulo Gestione Stampe)

##### Campi
UIDStampa: Guid

UIDAtto: Guid

Da: Int32 //la stampa è richiesta dalla pagina…

A: Int32 // …alla pagina

UIDUtenteRichiesta: Guid

DataRichiesta: DateTime

Invio: Boolean //Se true, la stampa è stata inviata correttamente al richiedente

DataInvio: DateTime

MessaggioErrore: String

Lock: Boolean //Blocca il record per impedire che una nuova schedulazione del modulo di stampa generi 2 volte la medesima stampa

DataLock: DateTime

PathFile: String //link che permette di scaricare la stampa

DataInizioEsecuzione: DateTime

DataFineEsecuzione: DateTime

Tentativi: Int32 //memorizza il numero di tentativi effettuati dal modulo di stampa per generare la stampa pdf, in modo da poter gestire gli errori
 
CurrentRole: Int32 //Ruolo dell’utente che ha richiesto la stampa

Scadenza: DateTime //data di scadenza della stampa (utilizzato per pulire il filesystem che memorizza i pdf delle stampe)

Ordine: Int32

QueryEM: String //Clausula WHERE della query sql che seleziona tutti gli em/subem da inserire nella stampa

NotificaDepositoEM: Boolean //Se true, indica che questa stampa è relativa all’invio del messaggio di notifica in differita dell’avvenuto deposito di un em/subem al suo presentatore

#### STATI_EM
Tabella di supporto per la memorizzazione degli STATI degli EM/SUBEM (bozza, depositato, approvato, ecc)

##### Campi
IDStato: Int32

Stato: String

icona: String

CssClass: String //la formattazione dell’etichetta dello stato visualizzata nell’applicazione viene gestita utilizzando la classe css indicata in questo campo

Ordinamento: Int32 //Campo utilizzato per ordinare gli em/subem in base al loro attuale stato

#### Tags
Tabella per la gestione dei tags inseriti sugli emendamenti

##### Campi
id: int 

tag: varchar
	
#### TIPI_ATTO
Tabella di supporto per la memorizzazione dei tipi di ATTI emendabili (per ora solo PDL)

##### Campi
 IDTipoAtto: Int32
 
 TipoAtto: String

#### TIPI_EM
Tabella di supporto per la memorizzazione del tipo di  EMENDAMENTO (soppressivo, modificativo, aggiuntivo)

##### Campi
IDTipo_EM: Int32

Tipo_EM: String

Ordine: Int32 //Campo utilizzato per generare in automatico l’ordinamento di votazione degli em/subem (prima i soppressivi, poi i modificativi, ecc)

#### TIPI_NOTIFICA
Tabella di supporto per la memorizzazione il TIPO di NOTIFICA

##### Campi
IDTipo: Int32

Tipo: String

#### TITOLI_MISSIONI
Tabella di supporto per la memorizzazione dei TITOLI relativi alle Missioni

##### Campi
NTitoloB: Int32

Descrizione: String

#### UTENTI_NoCons
Tabella che memorizza tutti gli utenti del sistema che non sono consiglieri o assessori (gestiti tramite la replica del database AnagraficaConsiglieri)

##### Campi
UIDPersona: Guid

id_persona: Int32

cognome: String

nome: String

email: String

foto: String

UserAD: String

id_gruppo_politico_rif: Int32

notifica_firma: Boolean

notifica_deposito: Boolean

RichiediModificaPWD: Boolean

Data_ultima_modifica_PWD: DateTime

pass_locale_crypt: String

attivo: Boolean

deleted: Boolean

#### join_GRUPPO_AD
Tabella che associa ad un Gruppo Politico il relativo Gruppo ActiveDirectory utilizzato per la gestione dei permessi

##### Campi
UID_Gruppo: Guid

id_gruppo: Int32

GruppoAD: String

GiuntaRegionale: Boolean

AbilitaEMPrivati: Boolean

id_AreaPolitica: Int32

id_legislatura: Int32

#### join_persona_AD
Tabella associa ogni consigliere/assessore con il relativo account ActiveDirectory utilizzato per il login

##### Campi
UID_persona: Guid

id_persona: Int32

UserAD: String

RichiediModificaPWD: Boolean

Data_ultima_modifica_PWD: DateTime

pass_locale_crypt: String



## Tabelle_replicate

Queste tabelle vengono replicate da un'altra base dati, per la gestione dei Consiglieri.
Indichiamo solamente la loro funzione, senza scendere nel dettaglio dei campi di ognuna.
 
#### cariche
Tabella di supporto contenente le cariche presenti in Consiglio regionale regionale della Lombardia
 
#### gruppi_politici
Tabella che memorizza tutte le formazioni politiche presenti nel Consiglio regionale della Lombardia

#### join_gruppi_politici_legislature
Tabella che mette in relazione un gruppo politico con la legislatura in cui è stato presente

#### join_persona_assessorati
Tabella che mette in relazione un assessore con il relativo/i assessorato/i

#### join_persona_gruppi_politici
Tabella che mette in relazione i consiglieri con i gruppi politici di appartenenza

#### join_persona_organo_carica
Tabella che mette in relazione i consiglieri con le cariche ricoperte all’interno di ogni legislatura in cui sono stati eletti

#### join_persona_recapiti
Tabella che associa a ogni consigliere/assessore l’indirizzo email a cui il sistema invia le notifiche

#### legislature
Tabella contenente l’anagrafica di tutte le legislature del Consiglio regionale della Lombardia

#### organi
Tabella contenente l’anagrafica di tutti gli organi presenti nelle diverse legislature del Consiglio regionale della Lombardia

#### persona
Tabella contenente l’anagrafica di tutti i consiglieri/assessori del Consiglio regionale della lombardia

#### tbl_recapiti
Tabella di supporto relativa al tipo di recapito gestito (email, telefono, cellulare, ecc)

#### tipo_organo
Tabella di supporto relativa al tipo di organo gestito


## Viste

#### View_assessori_in_carica
Vista che estrae l’elenco, con relativo GUID, dei componenti attuali della Giunta regionale

#### View_Composizione_GiuntaRegionale
Vista che estrae l’anagrafica dei componenti della Giunta Regionale (assessori/sottosegretari)

#### View_CONSIGLIERE_GRUPPO
Vista che visualizza i consiglieri della legislatura di riferimento con l’anagrafica del gruppo politico attuale

#### View_CONSIGLIERI_PEM
Vista che visualizza tutti i consiglieri della legislatura attiva

#### View_gruppi_politici_con_giunta
Vista tutti i gruppo politici della legislatura attiva più il gruppo fittizio “Giunta regionale”

#### View_PINS
Vista che unisce (esegue una union)  in un’unica “tabella” tutti i PIN assegnati (sia assegnati a consiglieri/assessori sia assegnati al personale delle segreterie politiche)

#### View_UTENTI
Vista che unisce (esegue una union) di tutti gli attori del sistema: consiglieri/assessori + altri utenti

#### View_consiglieri_in_carica
Vista che estrae l’anagrafica completa (GUID, id, nominativo, gruppo politico attuale, legislatura, ecc) dei consiglieri attualmente in carica

#### View_CAPIGRUPPO
Vista che estrae l’anagrafica completa (GUID, id, nominativo, gruppo politico attuale, legislatura, ecc) dei consiglieri capogruppo di tutti i gruppi politici


## Funzioni

#### consigliere_attivo
Restituisce true se il consigliere è attivo (non cessato dalla carica)

#### get_CaricaGiunta_from_UIDpersona
Restituisce l'elenco delle cariche di Giunta della persona indicata

#### get_CodGruppo_from_ID
Restituisce la sigla del gruppo politico indicato (es. PD)

#### get_GUIDCapogruppo_from_idGruppo
Restituisce l'identificativo del capogruppo relativo al gruppo idicato

#### get_GUIDgruppoAttuale_from_persona
Restituisce l'identificativo in formato GUID del gruppo politico del consigliere indicato

#### get_IDgruppoAttuale_from_persona
Restituisce l'identificativo in formato int del gruppo politico del consigliere indicato (id replicato dall'anagrafica consiglieri)

#### get_legislatura_attuale
Restituisce l'identificativo della legislatura attuale

#### get_legislatura_attuale_from_persona
Indica se la persona indicata fa parte della legislatura attuale

#### get_legislature_from_persona
Restituisce le legislature di cui ha fatto parte la persona

#### get_NomeGruppo_from_GUID
Resituisce il nome del gruppo a partire dal suo GUID (es. Movimento 5 Stelle)

#### get_PIN
Restituisce il PIN di un consigliere

#### get_ProgressivoEM
Restituisce il primo numero progressivo libero da assegnare ad un emendamento 

#### get_ProgressivoSUBEM
Restituisce il primo numero progressivo libero da assegnare ad un subemendamento 

#### get_SiglaGruppo_from_GUID
Resituisce la sigla del gruppo a partire dal suo GUID (es. M5S)


## Stored_procedure

#### COPIA_ATTO
Store procedure che esegue tutte le operazioni per spostare un atto (es. PDL) in un'altra seduta

#### DOWN_EM_TRATTAZIONE
Store procedure che esegue tutte le operazioni per spostare in una posizione successiva l'ordine di votazione di un emendamento

#### ORDINA_EM_TRATTAZIONE
Store procedure che esegue le operazioni di ordinamento automatico (di votazione) di tutti gli emendamenti depositati su un pdl. Ogni subemendamento va subito prima dell'emendamento a cui si riferisce

#### SPOSTA_EM_TRATTAZIONE
Store procedure che esegue tutte le operazioni per spostare nella posizione specificata l'ordine di votazione di un emendamento

#### UP_EM_TRATTAZIONE
Store procedure che esegue tutte le operazioni per spostare in una posizione precedente l'ordine di votazione di un emendamento


## Script_di_aggiornamento

La cartella `Database/06_updates` contiene gli script che portano un database esistente allo schema e ai dati richiesti dalle versioni successive delle applicazioni. Il nome comincia con la data (AAAA-MM-GG) e un progressivo: vanno eseguiti in quest'ordine e prima di aggiornare le applicazioni, perché il modello Entity Framework legge le nuove colonne e fallisce se non le trova. Gli script sono idempotenti: ogni colonna viene aggiunta solo se non esiste (`COL_LENGTH(...) IS NULL`) e ogni correzione di dati tocca solo le righe ancora da correggere, quindi si possono rieseguire. Su un database creato con gli script delle altre cartelle le colonne sono già presenti.

#### 2026-05-27_001_ATTI_DASI_EDMA_columns.sql
Aggiunge alla tabella ATTI_DASI le colonne EDMA_* che tracciano la protocollazione su EDMA

#### 2026-05-28_001_FILTRI_Modulo_column.sql
Aggiunge alla tabella FILTRI la colonna Modulo, con default 2 (DASI) per i filtri già salvati

#### 2026-06-18_001_EM_NascondiGruppo.sql
Aggiunge la colonna NascondiGruppo alle tabelle EM ed EM_Audit e ricrea il trigger TrigEM perché la copi nell'audit

#### 2026-09-10_001_REPORTS_FileSeparati.sql
Aggiunge alla tabella REPORTS la colonna FileSeparati, con default 0 per i report già salvati

#### 2026-11-02_001_ATTI_DASI_Timestamp_bozze.sql
Riporta a NULL la data di presentazione delle bozze DASI rimaste al 01/01/1970, il valore iniziale che l'entità ATTI_DASI dava a Timestamp fino al 2024

#### 2026-12-03_001_ORDINA_EM_TRATTAZIONE_sub.sql
Ricrea la procedura ORDINA_EM_TRATTAZIONE perché l'ordinamento automatico metta ogni subemendamento subito prima del suo emendamento


## Diagramma_Entita-Relazioni

Il diagramma risale al 2021: non comprende le tabelle del modulo DASI né quelle aggiunte in seguito.

![EntityDesignerDiagram](/Database/EntityDesignerDiagram.jpg)

