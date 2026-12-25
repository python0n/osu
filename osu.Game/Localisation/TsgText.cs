// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    /// <summary>
    /// Texts which only TSG has, so they are not in the translations of osu!. They are written in English in the code
    /// and shown in Polish when the game is in Polish.
    /// </summary>
    public static class TsgText
    {
        public const string NAMESPACE = @"tsg";

        public static LocalisableString Of(string english, params object?[] args) => new TranslatableString($@"{NAMESPACE}:{english}", english, args);

        internal static string? ToPolish(string english) => polish.GetValueOrDefault(english);

        internal static IEnumerable<string> Translated => polish.Keys;

        private static readonly Dictionary<string, string> polish = new Dictionary<string, string>
        {
            [@"Training center"] = @"Training center",
            [@"what your replays say and what to do about it"] = @"co mówią Twoje powtórki i co z tym zrobić",

            [@"What is this?"] = @"Co to jest?",
            [@"The training center looks at your replays and counts how your cursor and fingers land on jumps and streams. Then it compares you with other players of TSG at the same cursor speed and makes a plan for today with maps. Only you can see it."]
                = @"Training center liczy z Twoich powtórek, jak trafiasz skoki i streamy. Potem porównuje Cię z innymi graczami TSG przy tej samej prędkości kursora i układa plan na dziś razem z mapami. Widzisz to tylko Ty.",

            [@"Your numbers"] = @"Twoje liczby",
            [@"Asking the website..."] = @"Pytam stronę...",
            [@"See everything on the website"] = @"Zobacz wszystko na stronie",
            [@"TSG did not answer. Come back here in a moment."] = @"TSG nie odpowiada. Wróć tu za chwilę.",
            [@"There are too few plays with jumps to say anything yet. Play some more maps or add replays from stable below."]
                = @"Na razie jest za mało zagrań ze skokami, żeby coś powiedzieć. Zagraj jeszcze kilka map albo dodaj niżej powtórki ze stable.",
            [@"The website is counting your replays. The first time it can take a few minutes."] = @"Strona liczy Twoje powtórki. Za pierwszym razem może to potrwać kilka minut.",
            [@"From {0:N0} plays, the numbers from the last {1:N0}."] = @"Z {0:N0} zagrań, liczby z ostatnich {1:N0}.",
            [@"{0:N0} plays come from your computer."] = @"{0:N0} zagrań jest z Twojego komputera.",
            [@"New plays are being added..."] = @"Dochodzą nowe zagrania...",
            [@"server: {0:0.#}{1}"] = @"serwer: {0:0.#}{1}",

            [@"Stopping short"] = @"Niedolot",
            [@"How far before the centre the cursor stops on jumps. The radius is 100%."] = @"O ile przed środkiem kółka staje kursor na skokach. Cały promień to 100%.",
            [@"Spread"] = @"Rozrzut",
            [@"How widely your hits are spread. Less is a steadier hand."] = @"Jak szeroko rozchodzą się trafienia. Mniej znaczy pewniejsza ręka.",
            [@"Misses on jumps"] = @"Missy na skokach",
            [@"How many notes on jumps end as a miss."] = @"Ile nut na skokach kończy się missem.",
            [@"UR on jumps"] = @"UR na skokach",
            [@"How evenly you tap. Less is more even."] = @"Jak równo klikasz. Mniej znaczy równiej.",

            [@"In months when you play more ({0:N0} plays on average) the cursor stops {1:0.#}% before the centre, and when you play less ({2:N0} plays), {3:0.#}%."]
                = @"W miesiącach, gdy grasz więcej (średnio {0:N0} zagrań), kursor staje {1:0.#}% przed środkiem, a gdy mniej ({2:N0} zagrań), {3:0.#}%.",
            [@"The amount of playing alone does not seem to change your aim."] = @"Nie widać, żeby sama ilość grania zmieniała Ci celowanie.",
            [@"More playing goes together with better aim for you."] = @"Więcej grania idzie u Ciebie w parze z lepszym celowaniem.",
            [@"When you play more, your aim is worse. It may be tiredness, try shorter sessions."] = @"Gdy grasz więcej, celujesz gorzej. Może to zmęczenie, spróbuj krótszych sesji.",

            [@"How your aim changed"] = @"Jak zmieniał się Twój aim",
            [@"The history is split where stopping short changed for longer than a month."] = @"Historia jest podzielona tam, gdzie niedolot zmienił się na dłużej niż miesiąc.",
            [@"Period"] = @"Okres",
            [@"Misses"] = @"Missy",
            [@"Playcount a month"] = @"Playcount na miesiąc",
            [@"The spread stayed the same all the time and only how far you reach changed. So your hand is just as steady, the cursor only stops too early."]
                = @"Rozrzut był przez cały czas podobny, a zmieniało się tylko to, jak daleko dolatujesz. Ręka jest więc równie pewna, tylko kursor staje za wcześnie.",

            [@"Plan for today"] = @"Plan na dziś",
            [@"Minutes count by themselves when you play maps of the right kind on TSG, not only those from the list. Played somewhere else? Click the circle to tick an exercise."]
                = @"Minuty liczą się same, gdy grasz na TSG odpowiednie mapy, nie tylko te z listy. Grasz gdzie indziej? Kliknij kółko, żeby odhaczyć ćwiczenie.",
            [@"The plan is done. Now go and play what you like."] = @"Plan na dziś zrobiony. Możesz iść grać swoje.",
            [@"Maps around {0:0.0} stars"] = @"Mapy około {0:0.0} gwiazdki",
            [@"Easier"] = @"Łatwiejsze",
            [@"Harder"] = @"Trudniejsze",
            [@"Other maps"] = @"Inne mapy",
            [@"There are no fitting maps right now. Try easier or harder ones."] = @"Teraz nie ma pasujących map. Spróbuj łatwiejszych albo trudniejszych.",
            [@"{0} / {1} min"] = @"{0} / {1} min",
            [@"{0} / {1} tries on one map"] = @"{0} / {1} prób na jednej mapie",
            [@"done"] = @"zrobione",
            [@"Click to tick it for today"] = @"Kliknij, żeby odhaczyć na dziś",
            [@"Click to take the tick back"] = @"Kliknij, żeby cofnąć ptaszek",
            [@"Play"] = @"Graj",
            [@"Download"] = @"Pobierz",
            [@"Open this map in song select"] = @"Otwórz tę mapę w wyborze map",
            [@"Download this map"] = @"Pobierz tę mapę",

            [@"Reach the circle"] = @"Dolatuj do kółka",
            [@"The cursor stops {0:0.#}% of the radius before the centre. Goal: {1:0.#}%."] = @"Kursor staje o {0:0.#}% promienia przed środkiem. Cel: {1:0.#}%.",
            [@"Your best period was {0} - {1}: {2:0.#}%."] = @"Twój najlepszy okres to {0} - {1}: {2:0.#}%.",
            [@"10 minutes of jump maps you can handle. Aim for the far edge of the circle instead of the centre."]
                = @"10 minut map ze skokami, na których dajesz radę. Celuj w dalszą krawędź kółka, a nie w środek.",
            [@"Small circles"] = @"Małe kółka",
            [@"The spread of your hits is {0:0.#}%, the rest of the server has {1:0.#}%."] = @"Rozrzut trafień to {0:0.#}%, a u reszty serwera {1:0.#}%.",
            [@"You miss {0:0.#}% of the notes in jumps, the rest of the server {1:0.#}% at the same speed."] = @"Na skokach missujesz {0:0.#}% nut, a reszta serwera {1:0.#}% przy tej samej prędkości.",
            [@"15 minutes of maps with CS 4.5-5 or HR, easier than usual and without DT."] = @"15 minut map z CS 4.5-5 albo z HR, łatwiejszych niż zwykle i bez DT.",
            [@"Stay on the map"] = @"Zostań na mapie",
            [@"You leave {0:0}% of maps after one try. With one try you pass {1:0}%, with 4-6 tries in a row {2:0}%. Only plays on TSG count here, because stable does not keep failed tries."]
                = @"{0:0}% map zostawiasz po jednej próbie. Za jednym razem zdajesz {1:0}%, a przy 4-6 próbach z rzędu {2:0}%. Liczone tylko z gier na TSG, bo stable nie trzyma nieudanych prób.",
            [@"Give one map at least 5 tries. Here are some you left after a try or two. Come back to it tomorrow or the day after."]
                = @"Daj jednej mapie co najmniej 5 prób. Niżej są takie, które zostawiłeś po próbie albo dwóch. Wróć do niej jutro albo pojutrze.",
            [@"Play regularly"] = @"Graj regularnie",
            [@"In the last 4 weeks you had {0:0.#} sessions a week on average."] = @"W ostatnich 4 tygodniach masz średnio {0:0.#} sesji w tygodniu.",
            [@"Four short sessions a week are better than one long one."] = @"Lepiej 4 krótkie sesje w tygodniu niż jedna długa.",
            [@"Keep your streams"] = @"Podtrzymaj streamy",
            [@"You stream cleanly up to {0:0} BPM."] = @"Czysto streamujesz do {0:0} BPM.",
            [@"10 minutes of streams at this speed are enough to keep the form."] = @"10 minut streamów w tym tempie wystarczy, żeby nie stracić formy.",

            [@"Where the numbers come from"] = @"Skąd biorą się liczby",
            [@"Play on TSG"] = @"Graj na TSG",
            [@"Every osu! map you pass on TSG counts by itself, from this client and from stable. Easy, Half Time, Relax and Autopilot do not count."]
                = @"Każda mapa osu! zdana na TSG liczy się sama, z tego klienta i ze stable. Bez Easy, Half Time, Relaxa i Autopilota.",
            [@"Add what you played before"] = @"Dodaj to, co grałeś wcześniej",
            [@"osu!stable keeps replays of the maps you passed in Data\r and Replays, also those from the official server. The game reads them here and sends only the numbers. The replays stay on your computer and nothing in your stable folder is changed."]
                = @"osu!stable trzyma powtórki zdanych map w Data\r i Replays, także te z oficjalnego serwera. Gra czyta je tutaj i wysyła same liczby. Powtórki zostają na Twoim komputerze, a w folderze stable nic się nie zmienia.",
            [@"Add your playcount from bancho"] = @"Dodaj playcount z bancho",
            [@"Replays show only passed maps, so they don't say how much you really play. Choose since when you play and type in the numbers from the Play History chart on your osu! profile. Empty months are left out."]
                = @"Powtórki są tylko ze zdanych map, więc nie mówią, ile naprawdę grasz. Wybierz, od kiedy grasz, i przepisz liczby z wykresu historii grania na profilu osu!. Puste miesiące są pomijane.",

            [@"This works only on a computer with osu!stable."] = @"To działa tylko na komputerze z osu!stable.",
            [@"osu!stable folder"] = @"Folder osu!stable",
            [@"Click to choose the folder"] = @"Kliknij, żeby wybrać folder",
            [@"Remove what I added"] = @"Usuń to, co dodałem",
            [@"Removes the numbers counted from your computer. Plays from TSG stay."] = @"Usuwa liczby policzone z Twojego komputera. Gry z TSG zostają.",
            [@"Look for replays"] = @"Szukaj powtórek",
            [@"First the game only looks whose replays there are."] = @"Najpierw gra tylko sprawdza, czyje powtórki tam są.",
            [@"Looking through replays..."] = @"Przeglądam powtórki...",
            [@"Stop"] = @"Zatrzymaj",
            [@"Counting. It can take a few minutes. When you leave this screen it stops, and next time it goes on from the same place."]
                = @"Liczę. Może to potrwać kilka minut. Gdy wyjdziesz z tego ekranu, liczenie się zatrzyma, a następnym razem ruszy od tego samego miejsca.",
            [@"It did not work: TSG did not answer or the folder can't be read. What was sent so far is saved, so you can just try again."]
                = @"Nie udało się: TSG nie odpowiada albo nie da się odczytać folderu. To, co już wysłane, jest zapisane, więc po prostu spróbuj jeszcze raz.",
            [@"There are no osu! replays that count here. Is it the right folder?"] = @"Nie ma tu powtórek osu!, które się liczą. Czy to dobry folder?",
            [@"The folder can have replays of other players too. Tick the names you have played under:"] = @"W folderze mogą być też powtórki innych graczy. Zaznacz nicki, pod którymi grałeś:",
            [@"{0} ({1:N0} plays)"] = @"{0} ({1:N0} zagrań)",
            [@"Count {0:N0} plays"] = @"Policz {0:N0} zagrań",
            [@"Choose the osu!stable folder first."] = @"Najpierw wybierz folder osu!stable.",
            [@"Done. New plays in your numbers: {0:N0}."] = @"Gotowe. Nowe zagrania w Twoich liczbach: {0:N0}.",
            [@"Played on TSG, so already counted: {0:N0}."] = @"Zagrane na TSG, więc już policzone: {0:N0}.",
            [@"Added earlier: {0:N0}."] = @"Dodane wcześniej: {0:N0}.",
            [@"Without the beatmap on this computer: {0:N0}."] = @"Bez mapy na tym komputerze: {0:N0}.",
            [@"Too short or damaged: {0:N0}."] = @"Za krótkie albo uszkodzone: {0:N0}.",
            [@"Remove the plays counted from this computer?"] = @"Usunąć zagrania policzone z tego komputera?",
            [@"Plays from TSG stay, and your replays are not touched."] = @"Gry z TSG zostają, a powtórek nikt nie rusza.",
            [@"TSG did not answer, nothing was removed."] = @"TSG nie odpowiada, nic nie zostało usunięte.",

            [@"I play since"] = @"Gram od",
            [@"Save playcount"] = @"Zapisz playcount",
            [@"Saving..."] = @"Zapisuję...",
            [@"Saved months: {0:N0}, plays: {1:N0}."] = @"Zapisane miesiące: {0:N0}, zagrania: {1:N0}.",
            [@"TSG did not answer, nothing was saved. Try again."] = @"TSG nie odpowiada, nic nie zostało zapisane. Spróbuj jeszcze raz.",
        };
    }
}
