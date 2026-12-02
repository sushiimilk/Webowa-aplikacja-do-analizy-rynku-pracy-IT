# scraper – pobieranie ofert (Python)

Osobny program w Pythonie. Pobiera oferty z serwisów źródłowych (API, strony WWW) i zapisuje je surowe do tabeli `stg.RawOffers` w bazie. Dalszym przetwarzaniem zajmuje się backend.

## Struktura (tzw. *src layout* – standard w Pythonie)

```
scraper/
├── pyproject.toml            ← zależności i ustawienia narzędzi (zamiast requirements.txt)
├── src/rynekit_scraper/      ← kod programu (pakiet Pythona)
│   ├── main.py               ← punkt startowy: źródła → zapis do bazy
│   ├── models.py             ← RawOffer – jak wygląda pobrana oferta
│   ├── db.py                 ← połączenie z bazą i zapis do stg.RawOffers
│   ├── rate_limit.py         ← twardy limit zapytań (No Fluff Jobs), zapamiętywany między uruchomieniami
│   └── sources/              ← jeden plik = jedno źródło ofert
└── tests/                    ← testy (pytest), dane testowe w tests/data/
```

## Pierwsze uruchomienie (Windows)

```bash
cd src/scraper
python -m venv .venv
.venv\Scripts\activate
pip install -e ".[dev]"
```

`-e` instaluje pakiet „w trybie edycji” – zmiany w kodzie działają od razu. `[dev]` dodaje narzędzia: pytest i ruff.

## Uruchomienie scrapera

Scraper zapisuje do bazy, więc przed `rynekit-scraper`:

1. Baza działa i ma migracje (z katalogu głównego repo: `docker compose up -d`, potem `dotnet ef database update` – patrz główny README). Scraper nie tworzy tabel.
2. W głównym `.env` jest `MSSQL_SA_PASSWORD` (i opcjonalnie `MSSQL_PORT`, `SCRAPER_USER_AGENT`) – scraper sam znajduje ten plik, szukając od bieżącego katalogu w górę.

```bash
rynekit-scraper
```

Wynik: `Pobrano ofert: ~4300 (nowe: …, zaktualizowane: …)` – ok. 100 z Remote OK, ok. 1400 z SOLID.Jobs i ok. 2800 z No Fluff Jobs. Remote OK i SOLID pobierają się w kilka sekund, No Fluff Jobs **ok. 9 minut** (limit z warunków zgody; w logu `NoFluffJobs: strona N z …`) – nie przerywaj, zapis do bazy jest zatwierdzany dopiero na końcu. **Nie uruchamiaj dwóch scraperów naraz** – No Fluff Jobs zabrania równoległych zapytań (szczegóły: `sources/README.md`, „Warunki źródeł”). Ponowne uruchomienie nie tworzy duplikatów – znane oferty są aktualizowane (`MERGE`, patrz `docs/schemat-bazy.md`). Gdy źródło nie odpowiada, błąd trafia do logu, a pozostałe źródła działają dalej.

Scraper łączy się z `127.0.0.1`, a nie `localhost` – na części komputerów `localhost` wybiera IPv6 (`::1`), na którym kontener nie nasłuchuje, i połączenie kończy się timeoutem.

Limiter No Fluff Jobs zapisuje czasy zapytań w `~/.rynekit-scraper/nofluffjobs-requests.json` (katalog domowy, poza repo) – dzięki temu kolejne uruchomienie wie, ile zapytań poszło w ostatnich 5 minutach. Plik można usunąć, gdy scraper nie działał od co najmniej 5 minut.

Testy (`pytest`) nie potrzebują ani bazy, ani internetu.

## Komendy

| Komenda | Co robi |
|---|---|
| `rynekit-scraper` | Uruchamia scraper |
| `pytest` | Uruchamia testy |
| `ruff check .` | Sprawdza styl i błędy (jak ESLint dla Pythona) |
| `ruff check . --fix` | Poprawia automatycznie, co się da |
