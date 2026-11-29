# FailSafe WeatherMonitor – Inlämningsuppgift 2

En konsolapplikation i C# som läser väderdata från en lokal fil och hämtar aktuellt väder från Open-Meteo. Mätningarna sparas i SQL Server med Entity Framework Core.

## Funktioner

- Import av väderdata från fil med validering.
- Felaktiga rader sparas i bad_data.log.
- Decimalkomman omvandlas till punkter vid inläsning.
- Dubbletter med samma station och tidstämpel sparas inte igen.
- Aktuellt väder hämtas från Open-Meteo.
- Stationslista, mätningar och temperaturstatistik visas med Spectre.Console.
- Nätverksfel och saknade filer hanteras utan att programmet kraschar.
- Filinläsning, API-anrop och databasoperationer använder async/await.

## Teknik

C#, .NET 10, Entity Framework Core, SQL Server LocalDB och Spectre.Console.

## Starta programmet

1. Installera Visual Studio med stöd för .NET 10 och SQL Server Express LocalDB.
2. Klona eller ladda ner projektet.
3. Öppna FailSafe.WeatherMonitor.slnx i Visual Studio.
4. Låt Visual Studio återställa NuGet-paketen.
5. Kontrollera anslutningen WeatherDatabase i appsettings.json.
   Den använder (localdb)\MSSQLLocalDB och databasen FailSafeWeatherMonitor.
6. Öppna Tools → NuGet Package Manager → Package Manager Console.
7. Välj FailSafe.WeatherMonitor som Default project.
8. Kör Update-Database för att skapa databasen med befintliga migrations.
9. Starta med Debug → Start Without Debugging.

Menyn styrs med piltangenterna och Enter.
Internetanslutning behövs för API-anrop.

Projektet har testats på en ARM-dator med Platform target satt till x64.

## Datafil och fellogg

Datafilen ligger i projektets Files-mapp och kopieras till utdatamappen vid bygge.
bad_data.log skapas i programmets utdatamapp och skrivs över vid en ny import.

## Genomförda tester

Första importen i en tom databas gav:

- 145 importerade mätningar.
- 9 förkastade rader.
- 29 dubbletter.

En ny import av samma fil gav:

- 0 importerade mätningar.
- 9 förkastade rader.
- 174 dubbletter.

API-anrop och statistik har testats. Programmet har även testats utan internet och med saknad datafil. I båda fallen visas ett felmeddelande och användaren kan återgå till menyn.

## Avvikelse från uppgiftsbeskrivningen

Den medföljande CSV-filen innehåller 183 datarader, medan uppgiften anger 200.
Programmet korrigerar decimalkomman och får därför 9 felrader i loggen.
Uppgiften anger 14 felrader för G och 9 för VG.

Databasen körs lokalt. Molndatabas ingår inte i denna inlämning.
