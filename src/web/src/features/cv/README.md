# features/cv – dopasowanie CV do ofert

Strona `/cv`. Plik jest wysyłany do backendu, który rozpoznaje w nim technologie i dopasowuje oferty. Jak to działa: `Application/Cvs/README.md`.

| Plik | Co robi |
|---|---|
| `types.ts` | `CvAnalysis` (rozpoznane umiejętności + dopasowane oferty), `CvOfferMatch` |
| `api/analyze-cv.ts` | `analyzeCv(file, level)` – wysyła plik i wybrany poziom `POST /api/cv/analyze` jako `multipart/form-data` |
| `components/CvPage.tsx` | Strona. Stan analizy prowadzony ręcznie (`idle / loading / error / success`), bo startuje po kliknięciu, a nie po wejściu na stronę. Przy błędzie pokazuje komunikat z backendu (np. „W pliku nie ma tekstu”), jeśli przyszedł |
| `components/CvUploadForm.tsx` | Wybór pliku i poziomu stanowiska, walidacja (format, rozmiar) |
| `components/CvAnalysisResult.tsx` | Rozpoznane umiejętności i lista ofert z % dopasowania, stawkami, nazwą źródła i linkiem do oryginału. Gdy backend zwróci `hasEnoughSkills = false`, komunikat „za mało danych w CV” |
| `utils/seniority.ts` | Polskie nazwy poziomów i poziomy do wyboru w formularzu |
| `components/SkillTag.tsx` | Etykietka umiejętności (zwykła / „masz” / „brakuje”) |

`SkillTag` jest tu, bo na razie używa go tylko CV. Gdy będzie potrzebny w innej funkcji (np. na karcie oferty) – przenieś go do `components/ui/`.
