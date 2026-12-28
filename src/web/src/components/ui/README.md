# components/ui – podstawowe klocki interfejsu

Najmniejsze komponenty wielokrotnego użytku. Nie wiedzą nic o ofertach, CV ani backendzie – dostają dane przez propsy i tylko je rysują.

| Plik | Co to |
|---|---|
| `StatusMessage.tsx` | Komunikat „Ładowanie...”, „Brak danych” (`variant="info"`) albo błąd (`variant="error"`) |
| `SourceLink.tsx` | Link „Źródło: Remote OK ↗” do oryginalnego ogłoszenia. Dostaje gotową nazwę i adres (nazwę źródła daje `offerSourceLabel` z `lib/offer-sources.ts`) |
| `SalaryList.tsx` | Lista stawek, po jednej na typ umowy, albo „Wynagrodzenie nie podane”. Używana na karcie oferty i w wynikach CV |
| `ui.css` | Style komponentów z tego folderu |

Przyciski i pola formularzy nie mają komponentów – używamy zwykłych `<button className="button">`, `<input>`, `<select>` ze stylami z `app/index.css`.
