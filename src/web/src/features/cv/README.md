# features/cv – dopasowanie CV do ofert

Strona `/cv`. Plik jest wysyłany do backendu, który rozpoznaje w nim technologie i dopasowuje oferty. Jak to działa: `Application/Cvs/README.md`.

| Plik | Co robi |
|---|---|
| `types.ts` | `CvAnalysis` (rozpoznane umiejętności + dopasowane oferty), `CvOfferMatch` |
| `api/analyze-cv.ts` | `analyzeCv(file)` – wysyła plik `POST /api/cv/analyze` jako `multipart/form-data` |
| `components/CvPage.tsx` | Strona. Stan analizy prowadzony ręcznie (`idle / loading / error / success`), bo startuje po kliknięciu, a nie po wejściu na stronę. Przy błędzie pokazuje komunikat z backendu (np. „W pliku nie ma tekstu”), jeśli przyszedł |
| `components/CvUploadForm.tsx` | Wybór pliku i walidacja (format, rozmiar) |
| `components/CvAnalysisResult.tsx` | Rozpoznane umiejętności i lista ofert z % dopasowania, nazwą źródła i linkiem do oryginału |
| `components/CvSkillGaps.tsx` | „Czego warto się nauczyć” – technologie najczęściej brakujące w dopasowanych ofertach, z paskiem „w ilu ofertach z N” |
| `utils/skill-gaps.ts` | `getSkillGaps(matches)` – zlicza `missingSkills` z dopasowanych ofert (bez dodatkowego zapytania do backendu), sortuje malejąco i zwraca 8 pierwszych |
| `components/SkillTag.tsx` | Etykietka umiejętności (zwykła / „masz” / „brakuje”) |

`SkillTag` jest tu, bo na razie używa go tylko CV. Gdy będzie potrzebny w innej funkcji (np. na karcie oferty) – przenieś go do `components/ui/`.
