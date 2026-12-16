# Archery - Architektur und Businesslogik

Stand: 16.12.2026. Diese Dokumentation beschreibt den aktuell vorhandenen Qüllcode. Sie unterscheidet implementiertes Verhalten von Empfehlungen und noch offenen Themen. Sie ersetzt keine verbindliche fachliche Abnahme oder Betriebsfreigabe.

## Inhalt

1. [Zweck und Funktionsumfang](#1-zweck-und-funktionsumfang)
2. [Fachbegriffe und Datenmodell](#2-fachbegriffe-und-datenmodell)
3. [Projektarchitektur](#3-projektarchitektur)
4. [Geschäftsprozesse und Regeln](#4-geschäftsprozesse-und-regeln)
5. [Wertung mit Ratings](#5-wertung-mit-ratings)
6. [Statistiken im Detail](#6-statistiken-im-detail)
7. [API und Integrationsbeispiele](#7-api-und-integrationsbeispiele)
8. [Datenintegrität und Löschverhalten](#8-datenintegrität-und-löschverhalten)
9. [Entwicklungsumgebung und Datenbank](#9-entwicklungsumgebung-und-datenbank)
10. [Tests und Qualitätssicherung](#10-tests-und-qualitätssicherung)
11. [Leitfaden für neue Entwickler](#11-leitfaden-für-neue-entwickler)
12. [Wichtige Einstiegspunkte im Code](#12-wichtige-einstiegspunkte-im-code)

## 1. Zweck und Funktionsumfang

Archery ist eine Anwendung für die Verwaltung von Bogensport-Events auf Tierparcours und deren Ergebnisse. Es verwaltet:

- Parcours mit Name, Ort, Postleitzahl und Anzahl der Tiere/Ziele.
- Spieler mit Namen, Nickname und optionaler E-Mail-Adresse.
- Events mit Datum, Name und zugeordnetem Parcours.
- Teilnahmen von Spielern an Events.
- Einen Score je Teilnahme und Tiernummer.
- Gemeinsame Ratings, die Punkte und benötigte Pfeilnummer festlegen.
- Eventstatistiken, Ranglisten und Spielerstatistiken über mehrere Events.

Die Anwendung stellt diese Funktionen als HTTP-API bereit. `Archery.Web.App` enthält die implementierte Benutzeroberfläche. Die unten beschriebenen Statistikansichten sind Inhalte, die das Backend liefert und die Oberfläche darstellt.

Ein typischer Ablauf ist: Event mit Parcours und Spielern anlegen, Ergebnisse erfassen und anschliessend Statistiken abrufen. Ergebnisse können einzeln oder gesammelt für ein Event gespeichert werden.

## 2. Fachbegriffe und Datenmodell

### 2.1 Begriffe

| Begriff | Bedeutung |
|---|---|
| ArcheryTrail | Ein Parcours mit einer festgelegten Anzahl von Tieren/Zielen. |
| AnimalNumber | Nummer eines Tiers/Ziels im Parcours; nicht die Pfeilnummer. |
| Player | Spieler-Stammdatensatz, der in mehreren Events verwendet werden kann. |
| Event | Veranstaltung mit Name, Datum und genau einem Parcours. |
| PlayerEvent | Konkrete Teilnahme eines Spielers an einem Event. |
| Score | Gespeichertes Ergebnis einer Teilnahme an einem bestimmten Tier. |
| Rating | Gemeinsam verwendete Wertung aus Punkten und Pfeilnummer. |
| ScoredRound | In den Statistiken ein gespeicherter Score für ein Tier und eine Teilnahme; nicht ein ganzes Event oder ein einzelner Pfeil. |
| CumulativePoints | Laufende Summe der Punkte innerhalb eines Events für einen Spieler. |

**Wichtig:** `PlayerId`, `EventId`, `PlayerEventId` und `Score.Id` sind unterschiedliche Identitäten. Beim Speichern eines Scores wird `PlayerEventId` benötigt, nicht nur `PlayerId`.

### 2.2 Tabellen und Beziehungen

```text
ArcheryTrail (1) ---- (n) Event
							|
						   (1)
							|
						   (n)
Player (1) --------- (n) PlayerEvent (1) ---- (n) Score (n) ---- (1) Rating
```

| Tabelle | Wesentliche Spalten | Bedeutung |
|---|---|---|
| `archery_trail` | `id`, `name`, `location`, `postal_code`, `animal_count` | Parcours-Stammdaten. |
| `player` | `id`, `first_name`, `last_name`, `nick_name`, `email` | Spieler-Stammdaten. |
| `event` | `id`, `name`, `date`, `archery_trail_id` | Event und Parcourszuordnung. |
| `player_event` | `id`, `player_id`, `event_id` | Verbindung zwischen Spieler und Event. |
| `rating` | `id`, `arrow_number`, `points` | Wertungskatalog. |
| `score` | `id`, `animal_number`, `player_event_id`, `rating_id` | Ergebnis mit Verweis auf Teilnahme und Rating. |

Alle Entities haben einen ganzzahligen Primärschlüssel `Id`. EF verwendet durch seine Konventionen die Entity-Namen als Tabellennamen und die NamingConventions-Erweiterung für `snake_case`-Bezeichnungen.

Es gibt aktuell keine eigene Animal-Entity, keine Schussliste mit jedem einzelnen Pfeil und kein historisches Snapshot-Modell für Stammdaten.

### 2.3 Datenbankseitige Regeln

- Spieler-Nicknames sind eindeutig.
- Nicht-null E-Mail-Adressen sind eindeutig; die E-Mail ist optional.
- Die Kombination aus `PlayerId` und `EventId` ist eindeutig: ein Spieler kann nur einmal an demselben Event teilnehmen.
- Die Kombination aus `PlayerEventId` und `AnimalNumber` ist eindeutig: ein Ergebnis je Tier und Teilnahme.
- Die Kombination aus `Rating.ArrowNumber` und `Rating.Points` ist eindeutig.
- Die CHECK-Constraint `CK_Rating_Points_ArrowNumber` erlaubt nur die in Kapitel 5 aufgeführten Kombinationen.
- Scores müssen auf existierende Teilnahmen und Ratings verweisen.

Die EF-Entities begrenzen Namen und Feldlängen: Spieler-Vorname, Nachname und Nickname auf 45 Zeichen, E-Mail auf 128; Parcoursname und Ort auf 45, Postleitzahl auf 5; Eventname auf 100 Zeichen. Diese Entity-Beschränkungen sind nicht durchgängig als entsprechende API-Validierungsattribute in den Request-Modellen hinterlegt.

## 3. Projektarchitektur

### 3.1 Schichten und Verantwortlichkeiten

| Projekt | Aufgabe |
|---|---|
| `Archery.Web.API` | ASP.NET-Core-Host, Controller, Routing, HTTP-Antworten, Request-Validierung und Dependency Injection. |
| `Archery.Domain.Contract` | Service-Interfaces wie `IScoreService` und `IStatisticsService`. |
| `Archery.Domain.Logic` | Implementierungen der Services; aktuell weitgehend Weiterleitung an Repository-Interfaces. |
| `Archery.Domain.Model` | Fachliche Ein-/Ausgabemodelle, Statistikmodelle und gemeinsame ID-Schnittstelle; keine EF-Entities. |
| `Archery.Data.Contract` | Repository-Interfaces; beschreiben Datenzugriff anhand der Domain-Modelle. |
| `Archery.Data.Repository` | EF-Abfragen, Mapping zwischen Entities und Domain-Modellen, Geschäftsvalidierungen, Transaktionen und Statistikberechnung. |
| `Archery.Data.EF` | `ArcheryContext`, Entities, Beziehungen, Indizes, Constraints, Rating-Seeds, Migrationen und SQL-Testdaten. |
| `Archery.Data.Repository.Test` | xUnit-Integrationstests gegen eine echte MySQL/MariaDB-Datenbank. |
| `Archery.Web.App` | Platzhalter für eine spätere Oberfläche; nicht Teil der aktuellen .NET-Solution. |

Die Solution ist `Archery.slnx`. Alle .NET-Projekte zielen aktuell auf `net10.0`. Die Datenbankintegration verwendet EF Core 9.0.23, Pomelo 9.0.0, EFCore.NamingConventions 9.0.0 und MySqlConnector 2.6.1. Diese Paketversionen sind nicht automatisch identisch mit der .NET-Version.

### 3.2 Request-Fluss

```text
HTTP-/JSON-Request
	-> Controller
	-> Service-Interface / Service
	-> Repository-Interface / Repository
	-> ArcheryContext
	-> MySQL oder MariaDB

Antwort: Entity-Daten -> Domain-Modell -> HTTP-/JSON-Response
```

Beispiel: `GET /api/statistics/event/1` geht vom `StatisticsController` über `StatisticsService` zum `StatisticsRepository`. Das Repository lädt das Event mit Parcours, Teilnahmen, Spielern, Scores und Ratings und berechnet daraus ein `EventStatistics`-Modell.

Die derzeitige Geschäftslogik befindet sich überwiegend in den Repositories, nicht in den Services. Neue Entwickler sollten nicht allein vom Projektnamen `Domain.Logic` auf den tatsächlichen Ort einer Regel schliessen.

### 3.3 Abhängigkeiten

- Domain-Modelle sind die gemeinsamen Datenverträge.
- Domain- und Data-Contracts referenzieren Domain-Modelle.
- Domain-Services verwenden Data-Contracts, nicht konkrete EF-Repositories.
- Repositories verwenden Data-Contracts, Domain-Modelle und Data.EF.
- Data.EF referenziert derzeit Data.Contract und erreicht damit auch gemeinsame Domain-Typen.
- Der API-Host kennt die konkreten Implementierungsschichten zur Registrierung.

`AddRepositories()` und `AddServices()` registrieren alle sechs Funktionsbereiche: Parcours, Events, Teilnahmen, Spieler, Scores und Statistiken. Services und Repositories sind `Scoped`; der DbContext wird ebenfalls über `AddDbContext` registriert. Kein DbContext darf als gemeinsam verwendeter Singleton oder parallel für mehrere Datenbankoperationen benutzt werden.

### 3.4 Modellkonventionen

- `*Addable`: Eingabemodell zum Erstellen ohne generierte ID.
- `*Changeable`: Modell mit ID für Änderungen bzw. einfache Antworten.
- `EventFull`: Eventdetails einschliesslich Parcours und Spielern mit Teilnahme-ID.
- `EventPlayer`: Spielerinformationen plus `PlayerEventId`.
- Statistikmodelle sind berechnete Lesemodelle, keine gespeicherten Tabellen.

Leseabfragen verwenden meist `AsNoTracking()`. Schreiboperationen laden und verändern getrackte Entities und speichern mit `SaveChangesAsync`. Controller, Services und Repositories reichen `CancellationToken` weiter.

## 4. Geschäftsprozesse und Regeln

### 4.1 Parcoursverwaltung

Parcours können erstellt, gelesen, aktualisiert und gelöscht werden. Ein von einem Event verwendeter Parcours darf nicht gelöscht werden.

`AnimalCount` ist die Grundlage für die geplanten Runden eines Events und für die obere Tiernummerngrenze beim Batch-Import. Eine Änderung der Tieranzahl kann daher die Statistik bestehender Events beeinflussen. Es gibt aktuell keine Versionierung oder automatische Prüfung, ob bestehende Scores nach einer solchen Änderung noch zum Parcours passen.

### 4.2 Spielerverwaltung

Spieler können über die Spieler-API separat verwaltet werden. Beim Erstellen und Aktualisieren prüft das Repository Nickname und nicht-null E-Mail auf Duplikate; eindeutige Datenbankindizes sichern dies zusätzlich ab.

**Aktueller Stand:** Spieler werden physisch gelöscht. Zugehörige Teilnahmen und Scores werden dabei kaskadierend entfernt.

**Bekannte Einschränkung:** Die Duplikatprüfung bei Updates schliesst die eigene Spieler-ID derzeit nicht aus. Ein Update mit unverändertem Nickname oder unveränderter E-Mail kann deshalb als Duplikat abgelehnt werden. Dies ist eine Implementierungsgrenze und keine beabsichtigte fachliche Regel.

### 4.3 Event anlegen

`POST /api/events` erwartet Eventname, Datum, einen eingebetteten neuen Parcours und mindestens einen eingebetteten neuen Spieler.

Das Repository:

1. Prüft, ob der Parcours vorhanden und mindestens ein Spieler angegeben ist.
2. Beginnt eine explizite Datenbanktransaktion.
3. Erstellt einen neuen Parcours.
4. Erstellt neue Spieler.
5. Erstellt das Event und die zugehörigen `PlayerEvent`-Teilnahmen.
6. Bestätigt die Transaktion erst nach allen erfolgreichen Speichervorgängen.

Ein Fehler soll keine halbfertige Eventanlage hinterlassen. Duplikate bei Spieler-Nickname/E-Mail werden als Konflikt behandelt.

**Wichtig für Integrationen:** Diese Eventanlage übernimmt keine vorhandenen Parcours- oder Spieler-IDs. Auch ein bereits separat angelegter Parcours wird hier nicht automatisch wiederverwendet. Vorhandene Spieler können nachträglich über die Teilnahme-API einem existierenden Event zugeordnet werden. Eine Event-Erstellung direkt mit vorhandenen Stammdaten ist aktuell kein eigener API-Anwendungsfall.

Die einfache Eventantwort und Eventliste enthalten `Id`, `Name` und `Date`. `GET /api/events/{id}` liefert zusätzlich den Parcours und die Spieler mit Teilnahme-IDs. Ein Eventupdate ändert nur Name und Datum, nicht Parcours oder Teilnehmerliste.

### 4.4 Teilnahmen verwalten

Eine Teilnahme verweist auf einen existierenden Spieler und ein existierendes Event. Doppelte Registrierungen desselben Spielers zum selben Event werden abgelehnt. Bei Updates wird die eigene Teilnahme aus der Duplikatprüfung ausgeschlossen.

Die Teilnahme-API kann eine Teilnahme auch auf einen anderen Spieler oder ein anderes Event umhängen. Bestehende Scores bleiben an derselben `PlayerEventId`; ihre statistische Zuordnung ändert sich damit. Eine zusätzliche Prüfung bestehender Ergebnisse gegen den neuen Parcours findet hierbei nicht statt.

### 4.5 Einzelne Scores erfassen und korrigieren

Ein Score-Request enthält `PlayerEventId`, `AnimalNumber` und `Points`. Das Repository:

- prüft die Existenz der Teilnahme;
- löst den Punktwert zu einem vorhandenen Rating auf;
- prüft, ob bereits ein anderer Score für die Teilnahme und Tiernummer existiert;
- speichert `RatingId` statt Punkten in der Score-Tabelle.

Beim Update wird zürst der zu ändernde Score gesucht und die eigene Score-ID aus der Duplikatprüfung ausgeschlossen. Ein Update kann Tiernummer, Teilnahme und Ratingreferenz ändern. Es verändert nicht den gemeinsam verwendeten Rating-Datensatz.

**Validierungsgrenze:** Die Einzel-Score-Operation prüft im Repository aktuell weder positive Tiernummern noch die obere Grenze `AnimalCount`. Diese Regeln sind im Batch-Pfad vorhanden. API-Routen prüfen positive IDs, aber nicht automatisch die Tiernummer im Score-Body.

### 4.6 Scores gesammelt für ein Event erfassen

`POST /api/scores/event/{eventId}` verarbeitet nach Teilnahmen gruppierte Ergebnisse. Es handelt sich um einen Insert, nicht um einen Upsert oder die Ersetzung aller Eventergebnisse.

Geprüft werden:

- mindestens eine Teilnahmegruppe;
- mindestens ein Score pro Gruppe;
- positive Teilnahme-IDs und positive Tiernummern;
- Punktwerte, für die ein Rating existiert;
- keine doppelten Teilnahme-/Tiernummernpaare im Request;
- Existenz des Events;
- Tiernummern höchstens so gross wie `AnimalCount` des Eventparcours;
- Existenz aller Teilnahmen und Zugehörigkeit zu genau diesem Event;
- keine Konflikte mit bereits gespeicherten Scores.

Die Scores werden gemeinsam in einem `SaveChangesAsync` gespeichert. Bei transaktionaler Datenbankunterstützung ist die Speicherung eines solchen Batches atomar: scheitert ein Insert, darf nicht nur ein Teil des Batches gespeichert bleiben. Ein Uniqü-Constraint-Fehler mit Datenbankcode 1062 wird als Konflikt übersetzt. Andere Datenbankfehler werden nicht pauschal als fachlicher Erfolg oder Konflikt versteckt.

Teilweise Erfassung ist erlaubt: Ein Batch muss nicht alle Tiere und Teilnehmer enthalten. Das ist die Grundlage für einen laufenden Erfassungsfortschritt.

## 5. Wertung mit Ratings

### 5.1 Aktueller Wertungskatalog

| RatingId | Points | ArrowNumber |
|---:|---:|---:|
| 1 | 20 | 1 |
| 2 | 18 | 1 |
| 3 | 16 | 1 |
| 4 | 14 | 2 |
| 5 | 12 | 2 |
| 6 | 10 | 2 |
| 7 | 8 | 3 |
| 8 | 6 | 3 |
| 9 | 4 | 3 |
| 10 | 0 | 3 |

`ArrowNumber` bezeichnet den Pfeil, mit dem die Wertung erzielt wurde, und wird als Anzahl der bis dahin benötigten Pfeile interpretiert. Ein Ergebnis mit 12 Punkten bedeutet somit zwei Pfeile. Der Wert 0 steht im aktuellen Modell für einen Fehlschuss nach drei Pfeilen.

Welche konkreten Trefferzonen die drei Punktwerte je Pfeil repräsentieren, ist nicht als eigene Entity oder Regel hinterlegt. Ebenso werden keine getrennten Ergebnisse aller zuvor abgegebenen Pfeile gespeichert.

### 5.2 Warum Ratings gemeinsam gespeichert werden

Viele Scores haben dieselbe Wertung. Statt Punkte und Pfeilnummer pro Score zu wiederholen, verweist jeder Score auf einen gemeinsamen Rating-Datensatz. Die API behält `Points` im Ein- und Ausgabeformat bei; die interne Normalisierung ist für den API-Verbraucher damit transparent.

Ratings werden durch EF `HasData` und die Migration bereitgestellt; das SQL-Testdatenskript legt den gleichen Katalog nach dem Leeren der Tabellen erneut an. Es gibt derzeit keinen Rating-Controller und keine fachliche API zum Bearbeiten des Wertungskatalogs.

Rating-IDs sind Referenzen, keine Punktwerte. Eine ID von 3 bedeutet 16 Punkte, nicht 3 Punkte. Neue Integrationen sollten die API-Punktwerte verwenden und interne IDs nicht mit Punkten verwechseln.

### 5.3 Auswirkungen von Rating-Änderungen

Ratings werden von vielen Scores geteilt. Eine direkte Änderung ihrer Punkte oder Pfeilnummer beeinflusst daher rückwirkend alle darauf basierenden Statistiken. Ein Rating, das von Scores verwendet wird, kann wegen `Restrict` nicht gelöscht werden.

Eine andere Wertungsordnung erfordert eine abgestimmte Änderung von Seeds, CHECK-Constraint, Migration, Testdaten, Tests und API-/Statistiksemantik. Falls verschiedene Wertungssysteme parallel oder historisch gelten sollen, ist ein explizites Versionierungsmodell erforderlich; das ist aktuell nicht implementiert.

## 6. Statistiken im Detail

### 6.1 Gemeinsame Berechnungsgrundlagen

Die Statistiken werden bei jedem Abruf im `StatisticsRepository` neu berechnet. Es gibt keine gespeicherten Summen, keinen Statistikcache und keine vorab materialisierten Ranglisten.

- Berücksichtigt werden nur vorhandene Scores.
- Ein fehlender Score bedeutet "noch nicht erfasst", nicht 0 Punkte.
- Ein vorhandener Score mit 0 Punkten ist eine erfasste Runde und zählt mit drei Pfeilen.
- Prozentwerte liegen in der Skala 0 bis 100, nicht 0 bis 1.
- Divisionen liefern `decimal?`. Bei einem Nenner von 0 wird `null` geliefert.
- Es wird keine feste fachliche Rundung auf beispielsweise zwei Nachkommastellen vorgenommen.
- Änderungen und Löschungen an Scores oder Beziehungen wirken sich beim nächsten Abruf aus.

Für die Oberfläche sollte `null` beispielsweise als "Noch keine Daten" oder "-" dargestellt werden. Es darf nicht pauschal mit dem fachlich anderen Wert 0 gleichgesetzt werden.

### 6.2 Event-Gesamtstatistik

Endpunkt: `GET /api/statistics/event/{eventId}`. Rückgabemodell: `EventStatistics`.

| Feld | Bedeutung / Berechnung |
|---|---|
| `EventId`, `EventName` | Identität und Name des Events. |
| `AnimalCount` | Aktülle Tieranzahl des zugeordneten Parcours. |
| `TotalPoints` | Summe aller Rating-Punkte aller Event-Scores. |
| `ArrowCount` | Summe aller Rating-Pfeilnummern aller Event-Scores. |
| `ScoredRounds` | Anzahl aller gespeicherten Scores im Event. |
| `TotalRounds` | `AnimalCount * Anzahl registrierter Teilnahmen`. |
| `AveragePointsPerArrow` | `TotalPoints / ArrowCount`; `null` ohne Pfeile. |
| `FirstArrowHitPercentage` | `100 * Anzahl Scores mit ArrowNumber == 1 / ScoredRounds`; `null` ohne Scores. |
| `ProgressPercentage` | `100 * ScoredRounds / TotalRounds`; `null`, wenn keine geplanten Runden vorhanden sind. |
| `LeaderPlayerIds` | IDs aller führenden Spieler mit mindestens einem Score. |
| `Players` | Statistik aller registrierten Teilnehmer, auch ohne Scores. |

Die Fortschrittsanzeige beschreibt den **Erfassungsfortschritt**, nicht den physischen Standort der Spieler im Parcours. Sie ist kein Zeitplan und kein Live-Tracking.

Die Anzahl aller Teilnahmen geht in `TotalRounds` ein, unabhängig davon, ob diese Spieler bereits Ergebnisse haben. Nachregistrierungen können den Fortschrittsprozentsatz senken. Die Implementierung begrenzt Prozentwerte nicht künstlich auf 100; unpassende Tiernummern aus anderen Schreibpfaden oder spätere Parcoursänderungen können deshalb inkonsistente Fortschrittswerte verursachen.

### 6.3 Rangliste und Führende

`Players` wird nach Gesamtpunkten absteigend und bei gleichen Punkten nach `PlayerId` aufsteigend sortiert. Die ID-Sortierung ist eine technische stabile Reihenfolge, keine sportliche Stichentscheidung.

Für `LeaderPlayerIds` werden nur Spieler mit mindestens einem Score berücksichtigt. Alle Spieler mit der höchsten Gesamtpunktzahl werden als Führende geliefert. Es gibt keine Zusatzwertung nach Pfeilanzahl, Trefferquote oder Anzahl vollständiger Runden.

Ein Spieler mit einem erfassten Null-Punkte-Score kann bei ansonsten fehlenden Scores führen. Gibt es überhaupt keine Scores, bleibt `LeaderPlayerIds` leer; es werden nicht alle Teilnehmer als Sieger ausgegeben.

Die Rangliste vergleicht die bisher erzielten Gesamtpunkte. Bei unterschiedlich weit fortgeschrittener Erfassung ist sie vorläufig und nicht nach Rundenanzahl normalisiert.

### 6.4 Statistik je Spieler innerhalb eines Events

Ein Eintrag in `EventStatistics.Players` ist ein `EventPlayerStatistics`:

| Feld | Bedeutung / Berechnung |
|---|---|
| `PlayerId` | Spieler-ID. |
| `PlayerEventId` | Teilnahme-ID für dieses Event. |
| `NickName` | Aktueller Nickname. |
| `TotalPoints` | Summe der Punkte der Teilnahme. |
| `ScoredRounds` | Anzahl erfasster Scores dieser Teilnahme. |
| `ArrowCount` | Summe der Pfeilnummern dieser Scores. |
| `AveragePointsPerRound` | `TotalPoints / ScoredRounds`; `null` ohne Scores. |
| `FirstArrowHitPercentage` | Anteil der erfassten Scores mit erstem Pfeil, in Prozent. |
| `ScoreProgress` | Nach Tiernummer sortierte Einzelwerte und laufende Punktesummen. |

Ein Spieler ohne Scores bleibt in der Liste: Punkte, Runden und Pfeile sind 0, Durchschnitt und Trefferquote sind `null`, die Fortschrittsliste ist leer.

### 6.5 ScoreProgressPoint und CumulativePoints

`ScoreProgressPoint` ist kein gespeicherter Score, sondern ein berechneter Datenpunkt für den Ergebnisverlauf:

- `AnimalNumber`: Tiernummer.
- `Points`: Punkte an diesem Tier.
- `CumulativePoints`: Summe aller erfassten Punkte dieser Teilnahme bis einschliesslich dieses Tiers, nach Tiernummer sortiert.

Beispiel mit einer noch nicht erfassten Tiernummer 3:

| AnimalNumber | Points | CumulativePoints |
|---:|---:|---:|
| 1 | 20 | 20 |
| 2 | 10 | 30 |
| 4 | 0 | 30 |
| 5 | 16 | 46 |

Für Tier 3 wird kein künstlicher Null-Datenpunkt erzeugt. Der Verlauf ist nach Tiernummer sortiert, nicht nach Speicherdatum. Das letzte `CumulativePoints` entspricht der Gesamtpunktzahl dieser Teilnahme. Eine Korrektur eines früheren Tiers verändert alle nachfolgenden kumulierten Werte.

Mögliche Darstellung: Tiernummer auf der X-Achse, `CumulativePoints` auf der Y-Achse; `Points` kann zusätzlich als Einzelwert angezeigt werden.

### 6.6 Spieler-Gesamtstatistik über mehrere Events

Endpunkt: `GET /api/statistics/player/{playerId}`. Rückgabemodell: `PlayerStatistics`.

| Feld | Bedeutung / Berechnung |
|---|---|
| `PlayerId`, `NickName` | Spieleridentität und aktueller Nickname. |
| `PlayedEvents` | Anzahl Teilnahmen, für die mindestens ein Score vorhanden ist. |
| `TotalPoints` | Summe aller Punkte über alle Teilnahmen dieses Spielers. |
| `ScoredRounds` | Anzahl aller erfassten Scores dieses Spielers. |
| `AveragePointsPerRound` | Gesamtpunkte geteilt durch alle erfassten Runden. |
| `FirstArrowHitPercentage` | Anteil der Erstpfeil-Scores an allen erfassten Scores des Spielers. |
| `Events` | Eventhistorie aller registrierten Teilnahmen, auch solcher ohne Scores. |

`PlayedEvents` bedeutet nicht "vollständig abgeschlossen". Bereits ein einzelner Score genügt. Eine Registrierung ohne Ergebnis erscheint in `Events`, erhöht aber `PlayedEvents` nicht.

Die Gesamtmittelwerte werden aus allen Scores berechnet, nicht als ungewichtetes Mittel der einzelnen Eventmittelwerte. Events mit mehr erfassten Runden haben daher entsprechend mehr Gewicht.

### 6.7 Eintrag in der Spieler-Eventhistorie

Ein `PlayerEventStatistics` enthält:

- `EventId`, `PlayerEventId`, `EventName`, `Date`.
- `ArcheryTrailId`, `ArcheryTrailName`, `ArcheryTrailLocation`.
- `TotalPoints`, `ScoredRounds`, `AveragePointsPerRound`, `FirstArrowHitPercentage` für diese Teilnahme.

Die Historie ist nach Eventdatum aufsteigend und danach nach Event-ID aufsteigend sortiert: ältere Events zürst. Sie enthält aktuell weder einen Rang noch `ScoreProgress`, `ArrowCount` oder einen eigenen Fortschrittsprozentsatz je Historieneintrag.

### 6.8 Rechenbeispiele

**Ein Spieler in einem Event:** Scores mit 20, 10 und 0 Punkten ergeben:

- Gesamtpunkte: `20 + 10 + 0 = 30`.
- Erfasste Runden: 3.
- Pfeile: `1 + 2 + 3 = 6`.
- Punkte je Runde: `30 / 3 = 10`.
- Erstpfeilquote: `100 * 1 / 3 = 33,333... %`.
- Kumulierte Punkte: 20, 30, 30.

**Event mit fünf Teilnehmern und 30 Tieren:** Sind bisher die fünf Scores 20, 10, 0, 16 und 8 gespeichert:

- `TotalRounds = 5 * 30 = 150`.
- `ScoredRounds = 5`.
- `TotalPoints = 54`.
- `ArrowCount = 1 + 2 + 3 + 1 + 3 = 10`.
- `AveragePointsPerArrow = 54 / 10 = 5,4`.
- `FirstArrowHitPercentage = 100 * 2 / 5 = 40 %`.
- `ProgressPercentage = 100 * 5 / 150 = 3,333... %`.

**Gewichteter Spielerdurchschnitt:** Ein Event mit 30 Punkten in drei Runden und ein weiteres mit 32 Punkten in zwei Runden ergeben `62 / 5 = 12,4` Punkte je Runde. Das einfache Mittel aus 10 und 16 wäre 13 und entspricht nicht der implementierten Gesamtberechnung.

### 6.9 Fehlende Daten und Auswirkungen von Änderungen

| Situation | Verhalten |
|---|---|
| Event oder Spieler existiert nicht | Statistik-Endpunkt liefert HTTP 404. |
| Event hat Teilnehmer, aber keine Scores | Punkte/Pfeile/Runden = 0, keine Führenden, Mittelwerte und Erstpfeilquote = `null`; Fortschritt bei positivem `TotalRounds` = 0. |
| Event hat keine Teilnehmer | Leere Teilnehmerliste, `TotalRounds = 0`, Fortschritt und Mittelwerte = `null`. |
| Spieler hat keine Teilnahmen | Leere Historie, `PlayedEvents = 0`, Punkte/Runden = 0, Mittelwert und Quote = `null`. |
| Teilnahme ohne Scores | Historieneintrag vorhanden, aber nicht als gespielt gezählt. |
| Erfasster Score mit 0 Punkten | Zählt als Runde, drei Pfeile, keine Erstpfeilwertung. |
| Score wird korrigiert/gelöscht | Summen, Quoten, Rangliste und Verlauf werden beim nächsten Abruf neu berechnet. |
| Stammdaten werden geändert | Aktülle Namen, Parcoursdaten und Eventdaten erscheinen auch in historischen Auswertungen. |

## 7. API und Integrationsbeispiele

### 7.1 Endpunkte

Alle Routen verwenden den Präfix `/api`. Die folgenden Beispiele verwenden die übliche Kleinschreibung der Controller-Routen.

| Bereich | Methoden und Pfade |
|---|---|
| Parcours | `GET /api/archerytrails`, `POST /api/archerytrails`; `GET`, `PUT`, `DELETE /api/archerytrails/{id}`. |
| Spieler | `GET /api/players`, `POST /api/players`; `GET`, `PUT`, `DELETE /api/players/{id}`. |
| Events | `GET /api/events`, `POST /api/events`; `GET`, `PUT`, `DELETE /api/events/{id}`. |
| Teilnahmen | `GET /api/playerevents`, `POST /api/playerevents`; `GET`, `PUT`, `DELETE /api/playerevents/{id}`. |
| Einzel-Score | `POST /api/scores`; `GET`, `PUT`, `DELETE /api/scores/{id}`. |
| Event-Scores | `GET /api/scores/event/{eventId}`. |
| Event-/Spieler-Scores | `GET /api/scores/event/{eventId}/player/{playerId}`. |
| Spieler-Scores | `GET /api/scores/player/{playerId}`. |
| Batch-Erfassung | `POST /api/scores/event/{eventId}`. |
| Eventstatistik | `GET /api/statistics/event/{eventId}`. |
| Spielerstatistik | `GET /api/statistics/player/{playerId}`. |

Es gibt derzeit keinen allgemeinen `GET /api/scores`-Endpunkt und keine Rating-API. Listen sind nicht paginiert. Die meisten Listen haben keine ausdrücklich zugesicherte Sortierung; die Statistiksortierungen sind dagegen explizit definiert.

### 7.2 Beispiel: Event mit neuen Stammdaten

`POST /api/events`:

```json
{
  "name": "Frühlingsturnier",
  "date": "2027-04-10T10:00:00",
  "archeryTrail": {
	"name": "Waldparcours",
	"location": "Linz",
	"postalCode": "4020",
	"animalCount": 30
  },
  "players": [
	{
	  "firstName": "Anna",
	  "lastName": "Beispiel",
	  "nickName": "Waldpfeil",
	  "email": null
	}
  ]
}
```

Die Spielerwerte müssen zu den vorhandenen eindeutigen Stammdaten passen; die Beispiel-ID eines späteren Events oder einer Teilnahme ist nicht fest vorgegeben. Anschliessend `GET /api/events/{id}` abrufen, um die generierten `playerEventId`-Werte zu erhalten.

### 7.3 Beispiel: vorhandenen Spieler registrieren

`POST /api/playerevents`:

```json
{
  "eventId": 1,
  "playerId": 6
}
```

Die Antwort enthält eine eigene `id` für die Teilnahme. Diese ID wird beim Speichern der Scores verwendet.

### 7.4 Beispiel: einzelner Score

`POST /api/scores`:

```json
{
  "playerEventId": 1,
  "animalNumber": 1,
  "points": 20
}
```

Die Antwort ist ein `ScoreChangeable` mit generierter `id` sowie den Eingabefeldern. `ratingId` und `arrowNumber` sind nicht Bestandteil dieses aktuellen Score-API-Modells.

### 7.5 Beispiel: Batch-Erfassung

`POST /api/scores/event/1`:

```json
{
  "playerEvents": [
	{
	  "playerEventId": 1,
	  "scores": [
		{ "animalNumber": 1, "points": 20 },
		{ "animalNumber": 2, "points": 10 }
	  ]
	},
	{
	  "playerEventId": 2,
	  "scores": [
		{ "animalNumber": 1, "points": 16 }
	  ]
	}
  ]
}
```

Das Beispiel setzt passende vorhandene Teilnahmen und noch nicht erfasste Tiernummern voraus. Bereits vorhandene Ergebnisse verursachen einen Konflikt und werden nicht überschrieben.

### 7.6 HTTP-Verhalten und Fehler

- Erfolgreiche Leseoperationen: HTTP 200.
- Erfolgreiche Einzelanlagen: HTTP 201 mit `CreatedAtAction`, Ressource und Location-Verweis.
- Erfolgreiche Updates: HTTP 200 mit Ergebnis.
- Erfolgreiche Löschungen und Batch-Erfassung: HTTP 204 ohne Antwortinhalt.
- Fehlende Einzelressourcen: HTTP 404.
- Nicht passende Route-/Body-ID bei PUT: HTTP 400 mit Validierungsantwort.
- Invalides Batchformat: HTTP 400.
- Fachliche Konflikte, etwa doppelte Teilnahme oder doppelter Score: je nach Controller HTTP 409 mit Problemantwort.
- Fehlender Parcours bei der Eventanlage: explizite Behandlung als HTTP 412, sofern der Request bis zu dieser Repository-Prüfung gelangt.

`[ApiController]` aktiviert die ASP.NET-Core-Modellvalidierung. Positive Routen-IDs werden mit `[Range(1, int.MaxValü)]` geprüft. Das ist keine vollständige Validierung aller Body-Felder.

Score-Listenabfragen liefern eine leere Liste, wenn keine passenden Scores gefunden werden; daraus lässt sich nicht unterscheiden, ob die Filterressource fehlt oder nur noch keine Ergebnisse hat. Statistik- und Detailabfragen unterscheiden dies dagegen mit 404.

Fehlerantworten sind nicht vollständig vereinheitlicht: Einige Endpunkte liefern Text, andere ProblemDetails oder ValidationProblemDetails. Nicht explizit behandelte Datenbankfehler können als Serverfehler enden. API-Verbraucher sollten sich nicht auf einen einzigen gemeinsamen Fehler-JSON-Typ verlassen.

## 8. Datenintegrität und Löschverhalten

| Gelöschte Ressource | Wirkung im aktuellen Modell |
|---|---|
| Score | Nur dieser Score wird entfernt; Teilnahme und Rating bleiben. |
| PlayerEvent | Teilnahme und alle zugehörigen Scores werden entfernt. |
| Event | Event, Teilnahmen und deren Scores werden entfernt; Spieler und Parcours bleiben. |
| Player | Spieler, alle Teilnahmen und deren Scores werden entfernt. |
| ArcheryTrail | Löschung wird verhindert, solange Events darauf verweisen. |
| Rating | Löschung wird verhindert, solange Scores darauf verweisen; keine öffentliche Lösch-API. |

**Für Kunden wichtig:** Löschen von Spielern oder Events ist kein Archivieren und kein Ausblenden. Historische Auswertungen verlieren dabei Daten. Vor Einführung im Kundenbetrieb sind Aufbewahrung, Löschrechte und gegebenenfalls Archivierung/Anonymisierung fachlich zu klären.

Die Datenbankindizes sind die letzte Absicherung gegen konkurrierende Requests. Eine vorherige `AnyAsync`-Prüfung allein verhindert keine Race Conditions. Nicht alle Schreibpfade übersetzen nachträgliche Datenbankkonflikte in dieselbe HTTP-Antwort.

## 9. Entwicklungsumgebung und Datenbank

### 9.1 Voraussetzungen

- .NET-10-SDK und eine Entwicklungsumgebung mit Unterstützung für das `.slnx`-Format, beispielsweise Visual Studio.
- Ein erreichbarer MySQL-/MariaDB-Server, passend zum Pomelo-Provider.
- Für CLI-Migrationen das `dotnet ef`-Werkzeug in einer zur EF-Core-Version passenden Version.
- Ein Datenbankkonto mit den jeweils benötigten Rechten. Integrationstests benötigen insbesondere Rechte zum Anlegen und Entfernen isolierter Testdatenbanken und für Schemaänderungen.

### 9.2 Konfigurationsorte

| Ort | Verwendung |
|---|---|
| `Archery.Web.API\appsettings.Development.json` | Entwicklungsverbindung unter `ConnectionStrings:ArcheryContext`. |
| `Archery.Web.API\appsettings.json` | Allgemeine Host-/Loggingkonfiguration; derzeit keine allgemeine Datenbankverbindung. |
| `Archery.Data.EF\ArcheryContextFactory.cs` | Eigene Design-Time-Verbindung für EF-CLI-Kommandos. |
| `Archery.Data.Repository.Test\testsettings.json` | Verbindung für Repository-Integrationstests. |
| `Archery.Web.API\Properties\launchSettings.json` | Lokale Startprofile, URLs und Development-Umgebung. |

API, Design-Time-Factory und Tests verwenden getrennte Konfigurationswege. Eine Änderung der API-Verbindung ändert nicht automatisch die Verbindung der Migrationstools oder Tests.

Für den API-Host kann die Verbindung beispielsweise über die Umgebungsvariable `ConnectionStrings__ArcheryContext` gesetzt werden. Geheimnisse gehören nicht in die Versionsverwaltung. Für einen produktiven Host sind eigene Zugangsdaten mit begrenzten Rechten erforderlich; lokale Entwicklungsdefaults sind keine sichere Produktionskonfiguration.

`ServerVersion.AutoDetect` wird sowohl bei der Laufzeitkonfiguration als auch in Factory und Testsetup verwendet. Deshalb kann schon der Start oder die Migrationserzeugung scheitern, wenn der Datenbankserver nicht erreichbar ist.

### 9.3 Lokaler Ablauf

Aus dem Repository-Stamm:

```powershell
dotnet restore Archery.slnx
dotnet build Archery.slnx
dotnet ef migrations list --project Archery.Data.EF\Archery.Data.EF.csproj
dotnet run --project Archery.Web.API\Archery.Web.API.csproj --launch-profile https
```

Datenbankmigrationen dürfen erst nach Prüfung der Zielverbindung und des Migrationsskripts angewendet werden, siehe nächster Abschnitt. Die API führt beim Start keine automatische Migration oder Testdatenbefüllung aus.

Die lokalen Profile verwenden `http://localhost:5104` und `https://localhost:7238`. Das HTTPS-Profil kann ein vertrautes lokales Entwicklerzertifikat erfordern. In `Development` sind Swagger UI unter `/swagger` und das OpenAPI-Dokument unter `/openapi/v1.json` verfügbar. Diese Dokumentation wird ausserhalb der Development-Umgebung im aktuellen Host nicht eingeblendet.

### 9.4 Migrationen:

Vorhandene Migrationen:

- `20261209095218_Initial`.
- `20261216101728_NormalizeRating`.

Schema, Migrationshistorie und Modell-Snapshot müssen konsistent bleiben.

### 9.5 SQL-Testdaten

`Archery.Data.EF\SQL\Testdata.sql` enthält derzeit 10 Parcours, 7 Spieler, 2 Events, 9 Teilnahmen, 10 Ratings und 246 Scores. Es leert Tabellen per `TRUNCATE` und deaktiviert zeitweise Fremdschlüsselprüfungen.

**Dieses Skript ist destruktiv und darf niemals unkontrolliert gegen Kunden- oder Produktionsdatenbanken ausgeführt werden.** Es ist Test-/Demodatenmaterial, keine produktive Initialisierung oder Migration.

## 10. Tests und Qualitätssicherung

### 10.1 Testaufbau

`Archery.Data.Repository.Test` verwendet xUnit 2.9.3, Microsoft.NET.Test.Sdk, den Visual-Studio-Testadapter und coverlet.collector. Die Repositorytests sind mit `Category = Integration` markiert und verwenden eine echte Datenbank, keinen In-Memory-Ersatz.

`RepositoryTestsBase` implementiert `IAsyncLifetime`. Für jede Testinstanz wird:

1. die Testverbindung gelesen;
2. ein eindeutiger Datenbankname `archery_repository_test_<GUID>` erzeugt;
3. im Testdatenskript `USE archery;` durch diese isolierte Datenbank ersetzt;
4. das Schema per EF-Migration aufgebaut;
5. das SQL-Testdatenskript eingespielt;
6. nach dem Test die Datenbank gelöscht und der Context freigegeben.

Die Isolation verhindert, dass Tests gegenseitig ihre Daten verändern. Die Cleanup-Logik und die sichere Ersetzung des Datenbanknamens dürfen nicht umgangen werden.

### 10.2 Vorhandene Testbereiche

- `ArcheryTrailRepositoryTests`: Parcours-CRUD und Nutzung durch Events.
- `PlayerRepositoryTests`: Spieleroperationen und Duplikate.
- `EventRepositoryTests`: Eventanlage, Stammdaten/Teilnahmen und Eventoperationen.
- `PlayerEventRepositoryTests`: Registrierungen und Konflikte.
- `ScoreRepositoryTests` und `ScoreValidationTests`: Score-CRUD, Filter und Punktvalidierung.
- `EventScoresTests`: Batch-Erfassung, Validierungsfehler und atomare Speicherung.
- `StatisticsRepositoryTests`: Summen, gewichtete Durchschnitte, Ranglisten, Nullfälle und Pfeilstatistiken.
- `RatingTests`: Ratingkatalog, Constraints, Fremdschlüssel und Migrationsverhalten.

Dies sind vor allem Repository-Integrationstests. Sie ersetzen keine durchgängigen HTTP-/Controller-, Oberflächen- oder Lasttests und sind keine pauschale Zusicherung, dass alle aktuellen Tests auf jedem Datenbankstand bestehen.

### 10.3 Ausführung

In Visual Studio über den Test Explorer oder per CLI:

```powershell
dotnet test Archery.Data.Repository.Test\Archery.Data.Repository.Test.csproj
dotnet test Archery.Data.Repository.Test\Archery.Data.Repository.Test.csproj --filter "FullyQualifiedName~StatisticsRepositoryTests"
dotnet test Archery.Data.Repository.Test\Archery.Data.Repository.Test.csproj --filter "FullyQualifiedName~RatingTests"
```

Bei Datenbankverbindungsfehlern zürst Server, Port, Zugangsdaten und Rechte prüfen. Viele gleichzeitig fehlgeschlagene Tests können auf ein gemeinsames Setup-Problem zurückgehen, nicht auf viele einzelne Geschäftsfehler.

MySQL und MariaDB verwenden unterschiedliche Fehlernummern für CHECK-Verletzungen: MySQL 3819, MariaDB 4025. Der Ratingtest akzeptiert beide und prüft zusätzlich den konkreten Constraint-Namen. Eine beliebige `DbUpdateException` allein beweist nicht, dass die gewünschte Regel verletzt wurde.

## 11. Leitfaden für neue Entwickler

### 11.1 Empfohlene Einarbeitungsreihenfolge

1. Fachbegriffe, IDs und Löschverhalten dieser Dokumentation verstehen.
2. `Program.cs` und die beiden DI-Registrierungen lesen.
3. Einen Request vom Controller über Service und Repository bis zum DbContext verfolgen.
4. Domain-Modelle und EF-Entities getrennt betrachten; ein API-Feld muss nicht in derselben Form persistiert werden.
5. Entities und Migrationen vergleichen, insbesondere bei Ratings.
6. Integrationstestsetup lesen und einen gezielten Repositorytest ausführen.
7. Die zwei Statistikmodelle und das `StatisticsRepository` gemeinsam lesen.
8. Erst danach einen bestehenden Funktionsbereich erweitern.

### 11.2 Wo ändere ich was?

| Änderung | Betroffene Stellen |
|---|---|
| Neuer API-Anwendungsfall | Controller, Service-Interface/-Implementierung, Repository-Interface/-Implementierung und passende Modelle. |
| Neues Datenbankfeld oder Beziehung | EF-Entity/-Konfiguration, Migration und Snapshot, Mapping, gegebenenfalls API-Modell und Testdaten. |
| Neue Geschäftsvalidierung | Aktüll betroffener Repository-Schreibpfad; HTTP-Übersetzung im Controller und Tests mitprüfen. |
| Neue Statistikkennzahl | Statistikmodell, Berechnung im StatisticsRepository, Vertrag/API-Auswirkung, Rechentests und Dokumentation. |
| Andere Wertung | Ratings, Constraints, Seeds, Migrationen, Score-Auflösung, Statistikannahmen und Testdaten. |
| Neues Repository oder Service | Zusätzlich Registrierung in `AddRepositories` bzw. `AddServices`. |

### 11.3 Regeln für zuverlässige Erweiterungen

- Keine EF-Entities direkt als API-Vertrag ausgeben; vorhandene Domain-Modelle und Projektionen nutzen.
- Produktionscode an den Schnittstellen orientieren, auch wenn private Integrationstesthelfer konkrete Repositorytypen verwenden.
- Bei neuen Regeln alle Schreibpfade betrachten: Einzelanlage, Update, Batch und indirekte Änderungen über Beziehungen.
- Gemeinsame Ratings nicht beim Korrigieren eines Scores verändern.
- Fremdschlüssel und eindeutige Indizes nicht durch reine Vorabprüfungen ersetzen.
- Cancellation weiterreichen; async-Datenbankzugriffe nicht synchron blockieren.
- Bei reinen Lesepfaden Tracking vermeiden; benötigte Navigationen explizit laden oder in SQL projizieren.
- `!` an Navigationen ist keine Laufzeitvalidierung. Es setzt existierende FKs und korrekt geladene Navigationen voraus.
- Modell-, API- und Datenbankvalidierung unterscheiden; insbesondere `required` in C# garantiert nicht alle fachlichen String-, Zahlen- oder Datumsregeln.
- Statistiktests mit feststehenden Zahlen prüfen, einschliesslich Null-Punkte-Scores, fehlender Scores, Gleichständen und unterschiedlicher Eventgrössen.
- Bei Migrationen Bestandsdaten prüfen, nicht nur leere Schemaanlagen.
- Destruktive SQL-Skripte ausschliesslich auf isolierten Datenbanken verwenden.
- Tests nach dem fachlichen Gegenstand trennen und nur das Setup gemeinsam nutzen.
- Datentypen in Testdaten mit `TheoryData<...>` passend zu den Theorieparametern deklarieren.
- Neue Funktionen und bewusst geänderte Regeln hier nachziehen; Dokumentation nicht aus älteren Gesprächen ableiten, wenn der Code inzwischen anders ist.

## 12. Wichtige Einstiegspunkte im Code

| Thema | Datei / Verzeichnis |
|---|---|
| Host und Middleware | `Archery.Web.API\Program.cs` |
| HTTP-Endpunkte | `Archery.Web.API\Controllers` |
| Service-Verträge | `Archery.Domain.Contract` |
| Repository-Verträge | `Archery.Data.Contract` |
| Ein-/Ausgabemodelle | `Archery.Domain.Model` |
| Statistikfelder | `Archery.Domain.Model\Statistics\EventStatistics.cs`, `PlayerStatistics.cs` |
| Statistikformeln | `Archery.Data.Repository\StatisticsRepository.cs` |
| Score-Einzel-/Batchregeln | `Archery.Data.Repository\ScoreRepository.cs` |
| Transaktionale Eventanlage | `Archery.Data.Repository\EventRepository.cs` |
| Spieler-Duplikatprüfung | `Archery.Data.Repository\PlayerRepository.cs` |
| Teilnahmevalidierung | `Archery.Data.Repository\PlayerEventRepository.cs` |
| Datenbankschema und Beziehungen | `Archery.Data.EF\Entities`, `ArcheryContext.cs` |
| Wertungskatalog | `Archery.Data.EF\Entities\Rating.cs` |
| Schemäntwicklung | `Archery.Data.EF\Migrations` |
| Isolierter Testdatenaufbau | `Archery.Data.Repository.Test\RepositoryTestsBase.cs` |
| Test-/Demodaten | `Archery.Data.EF\SQL\Testdata.sql` |
