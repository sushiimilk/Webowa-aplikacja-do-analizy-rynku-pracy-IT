# Infrastructure/Documents – odczyt plików

| Plik | Co to |
|---|---|
| `CvTextReader.cs` | Implementacja `ICvTextReader`: wyciąga tekst z CV w formacie PDF (biblioteka PdfPig), DOCX (DocumentFormat.OpenXml) i TXT |

Plik uszkodzony, zabezpieczony hasłem albo bez tekstu (np. skan) kończy się `UnreadableCvFileException` z komunikatem dla użytkownika. Endpoint zamienia go na odpowiedź 422.

Skany nie są obsługiwane, bo wymagałyby OCR.
