/*
 * 2026-12-03 - 001 - ORDINA_EM_TRATTAZIONE: subemendamenti prima del padre - issue #1719
 *
 * L'ordinamento automatico dell'ordine di votazione ordinava ogni
 * subemendamento con le sue chiavi, uguali a quelle dell'emendamento padre ma
 * con una presentazione successiva: il subemendamento finiva sotto il padre e
 * perdeva il posto avuto al deposito (#1499). Ora si ordina con le chiavi del
 * padre e gli va subito prima; gli emendamenti restano nell'ordine di prima.
 *
 * Ricrea solo la procedura: puo' girare prima o dopo il deploy e si puo'
 * rieseguire. Gli ordini di votazione gia' calcolati non cambiano fino al
 * prossimo ordinamento automatico.
 */

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ORDINA_EM_TRATTAZIONE]
   @UIDAtto uniqueidentifier
AS
BEGIN
	SET NOCOUNT ON;
    DECLARE @Progressivo_Ordine int, @UIDEM uniqueidentifier;


	SET @Progressivo_Ordine = 1;
	/*SET @UIDAtto = '357DE0B0-358A-4722-8183-DD8B04978DDC' DA SOSTITUIRE CON UN PARAMETRO IN INPUT*/	

	/* Azzero il campo OrdineTrattazione per pulire l'ordinamento precedente */
	UPDATE EM set OrdineVotazione=0 where EM.IDStato<>0 and EM.DataElimina is null and EM.UIDAtto=@UIDAtto
	
	/* Il sub si vota subito prima del suo emendamento (#1499): si ordina con le chiavi del padre,
	   perche' con le sue, uguali ma presentate dopo, finirebbe sotto (#1719) */
	DECLARE the_cursor CURSOR FAST_FORWARD	
	FOR SELECT EM.UIDEM
		FROM   EM LEFT OUTER JOIN
               EM PADRE ON EM.Rif_UIDEM = PADRE.UIDEM INNER JOIN
               EM RIF ON RIF.UIDEM = ISNULL(PADRE.UIDEM, EM.UIDEM) LEFT OUTER JOIN
               PARTI_TESTO ON RIF.IDParte = PARTI_TESTO.IDParte LEFT OUTER JOIN
               TIPI_EM ON RIF.IDTipo_EM = TIPI_EM.IDTipo_EM LEFT OUTER JOIN
               TIPI_EM TIPI_SUB ON EM.IDTipo_EM = TIPI_SUB.IDTipo_EM LEFT OUTER JOIN
               ARTICOLI ON RIF.UIDArticolo = ARTICOLI.UIDArticolo LEFT OUTER JOIN COMMI on RIF.UIDComma = COMMI.UIDComma LEFT OUTER JOIN LETTERE on RIF.UIDLettera = LETTERE.UIDLettera
        WHERE  EM.IDStato<>0 and EM.DataElimina is null and EM.UIDAtto=@UIDAtto
		ORDER BY PARTI_TESTO.Ordine, RIF.NMissione, RIF.NProgramma, RIF.NTitoloB, RIF.NTitolo, RIF.NCapo, ARTICOLI.Ordine, COMMI.Ordine, LETTERE.Ordine, RIF.NLettera, RIF.NNumero, TIPI_EM.Ordine, RIF.OrdinePresentazione, RIF.[Timestamp] DESC,
			RIF.UIDEM, CASE WHEN EM.Rif_UIDEM IS NULL THEN 1 ELSE 0 END, TIPI_SUB.Ordine, EM.OrdinePresentazione, EM.[Timestamp] DESC

	OPEN the_cursor
	FETCH NEXT FROM the_cursor INTO @UIDEM

	WHILE @@FETCH_STATUS = 0
	BEGIN
		/* Modifico l'ordine di trattazione semplicemente aggiornandolo con il contatore progressivo Progressivo_ordine, in base all'order by fatta dalla query precedente*/
		UPDATE EM SET OrdineVotazione=@Progressivo_Ordine where UIDEM=@UIDEM
		SET @Progressivo_Ordine = @Progressivo_Ordine +1;
		FETCH NEXT FROM the_cursor INTO @UIDEM
	END

	CLOSE the_cursor
	DEALLOCATE the_cursor
END
GO
