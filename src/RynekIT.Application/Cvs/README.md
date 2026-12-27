# Application/Cvs – analiza CV

Folder nazywa się `Cvs`, a nie `Cv`, bo przestrzeń nazw `RynekIT.Application.Cv` zasłaniałaby encję `Cv` z Domain.

| Folder | Co robi | Endpoint |
|---|---|---|
| `AnalyzeCv/` | Rozpoznaje technologie w CV i zwraca najlepiej dopasowane oferty | `POST /api/cv/analyze` |

Analiza jest jednorazowa: CV nie jest zapisywane w bazie (tabela `Cvs` wymaga zalogowanego użytkownika, a logowania jeszcze nie ma).

## Przepływ

1. `AnalyzeCvCommand.Validate` sprawdza rozszerzenie (`.pdf`, `.docx`, `.txt`) i rozmiar (maks. 5 MB) – te same zasady co w formularzu na froncie.
2. `ICvTextReader` (implementacja w `Infrastructure/Documents`) wyciąga tekst z pliku. Plik uszkodzony, zabezpieczony hasłem albo bez tekstu (skan) kończy się `UnreadableCvFileException` → odpowiedź 422 z komunikatem dla użytkownika.
3. `SkillExtractor` szuka w tekście technologii ze słownika.
4. Handler dopasowuje CV do ofert i zwraca 10 najlepszych.

## Rozpoznawanie technologii (`SkillExtractor`)

- Słownik to skille z kategorią `Technology` i ich aliasy (np. `node.js` → `node`). Te same nazwy zapisuje ETL ofert, więc dopasowanie po nazwie działa dla CV i ofert jednakowo.
- Tekst jest dzielony na słowa z zachowaniem znaków `. # + -`, żeby rozpoznać `c#`, `c++`, `.net`, `node.js`. Kropka i myślnik na końcu słowa są obcinane (koniec zdania).
- Porównanie bez rozróżniania wielkości liter, tylko całe słowa (`java` nie zalicza się w `javascript`), także wyrażenia kilkuwyrazowe (`power bi`).
- `go`, `c`, `rest` i `ad` to też zwykłe słowa („zrobiłem go”, „w c”, „the rest of”, „ad hoc”), więc rozpoznajemy je tylko zapisane dokładnie jako `Go`, `C`, `REST` i `AD`. `golang` działa zawsze, bo to alias. „Azure AD” i „Azure Active Directory” to `entra id`, a nie `active directory`.

## Dopasowanie do ofert

- Bierzemy oferty, które mają co najmniej jedną technologię z CV.
- `matchPercent` = technologie oferty, które są w CV ÷ wszystkie technologie oferty (zaokrąglone).
- `matchedSkills` / `missingSkills` – technologie oferty, które w CV są / których brakuje.
- `source` / `sourceUrl` – źródło oferty i link do oryginału (warunki źródeł wymagają ich przy każdej wyświetlanej ofercie).
- Kolejność ustala wynik łączony (miara F1, czyli średnia harmoniczna dwóch udziałów):
  - jaką część technologii oferty masz w CV (to jest wyświetlany `matchPercent`),
  - jaką część technologii z CV oferta wykorzystuje.

  Sam `matchPercent` faworyzowałby oferty z jedną technologią: oferta wymagająca tylko `go` dawałaby 100% każdemu, kto zna Go. Wynik łączony obniża takie oferty, gdy CV ma więcej technologii, więc oferta 3 z 4 (75%) może stać wyżej niż oferta 1 z 1 (100%).
- Przy remisie decyduje `matchPercent`, potem liczba wspólnych technologii, potem nowsze oferty (wyższe `Id`).
- Liczymy tylko kategorię `Technology`, tak jak w statystykach, więc tagi typu `senior` czy `dev` nie obniżają dopasowania.
