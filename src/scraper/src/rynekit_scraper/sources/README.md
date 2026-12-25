# sources – źródła ofert

Każde źródło (Remote OK, Adzuna, Himalayas...) to osobny plik z klasą dziedziczącą po `OfferSource` z `base.py`.

| Plik | Źródło |
|---|---|
| `remoteok.py` | [Remote OK](https://remoteok.com) – publiczne API `https://remoteok.com/api` (~100 najnowszych ofert) |
| `solidjobs.py` | [SOLID.Jobs](https://solid.jobs/api-ofert-pracy) – publiczne API `https://solid.jobs/public-api/offers/IT` (~1400 ofert IT z widełkami i umiejętnościami; po 500 na stronę) |
| `nofluffjobs.py` | [No Fluff Jobs](https://nofluffjobs.com) – **za pisemną zgodą**, zapytanie strony `POST https://nofluffjobs.com/api/search/posting` (~2800 ofert IT; po 20 na stronę, ~140 stron, ok. 9 min) |

## Jak dodać źródło

```python
from collections.abc import Iterable

from rynekit_scraper.models import RawOffer
from rynekit_scraper.sources.base import OfferSource


class RemoteOkSource(OfferSource):
    name = "remoteok"

    def fetch(self) -> Iterable[RawOffer]:
        ...  # pobierz dane z API i dla każdej oferty: yield RawOffer(...)
```

1. Plik w tym folderze (wzór: `remoteok.py`).
2. Zaimplementuj `fetch()` – ma zwracać (`yield`) obiekty `RawOffer`.
3. Dodaj źródło do listy `sources` w `main()` w `main.py` – to jedyna zmiana poza nowym plikiem.
4. Dodaj test w `tests/` – najlepiej na zapisanej przykładowej odpowiedzi API, żeby test nie łączył się z internetem.

Zasady:

- `name` jest częścią klucza w bazie (`Source`) i filtrem w ETL – po pierwszym uruchomieniu nie wolno go zmieniać.
- `source_offer_id` musi być stały dla tej samej oferty przy każdym pobraniu.
- `raw_json` to cała oferta bez obróbki – czyszczenie danych robi ETL.

Przed dodaniem źródła sprawdź jego regulamin, limity zapytań i wymagania atrybucji.

## Warunki źródeł

Obowiązują wszędzie, gdzie pokazujemy oferty (frontend, eksporty).

**Przechowywanie ofert:** Remote OK i SOLID.Jobs nie wymagają usuwania ofert. Zapisane oferty zostają w bazie bez limitu czasu, także po zniknięciu ze źródła i po upływie `validTo`, i można je pokazywać oraz liczyć w statystykach. Obowiązek usuwania dotyczy **tylko No Fluff Jobs** (punkty 4 i 7 niżej).

**Remote OK** – przy każdej ofercie link do oryginału bez `rel="nofollow"` i podanie „Remote OK” jako źródła; nie wolno używać ich logo.

**SOLID.Jobs** – API jest publiczne i pozwala pokazywać oferty we własnej aplikacji ([FAQ](https://solid.jobs/api-ofert-pracy)); zgodę potwierdzili też mailowo 24.11.2026 w odpowiedzi na naszą prośbę, więc obowiązuje to, co w niej obiecaliśmy:

- przy każdej ofercie nazwa „SOLID.Jobs” i link z pola `url` – kandydat aplikuje u nich,
- nie używamy logo SOLID.Jobs; logo firm (`companyLogoUrl`) też pomijamy (regulamin daje do nich prawo tylko SOLID),
- nie przekazujemy ofert dalej (inne serwisy, Google Jobs / dane strukturalne `JobPosting`, LinkedIn),
- nie zapisujemy danych osobowych rekruterów; z opisu pokazujemy krótki fragment,
- projekt niekomercyjny (bez reklam i opłat).

Szczegóły techniczne SOLID.Jobs:

- każde zapytanie wymaga parametru `campaign` – u nas `projektinzynierski-uken-rynekit` (stała w `main.py`). SOLID dokleja go do linków ofert, żeby widzieć ruch od nas – **nie zmieniać**, tak jak `name`,
- nagłówek `X-Api-Version: 1.0` przypina wersję API (bez niego dostajemy najnowszą, która może zmienić format),
- limit 300 zapytań/min na IP; pobieramy 3 strony z 1 s przerwy. Błędu `429` nie ponawiamy – przy 3 zapytaniach dziennie praktycznie nie wystąpi, a gdyby wystąpił, źródło zostanie zalogowane jako nieudane i pobierze się przy następnym uruchomieniu,
- API pomija pola z wartością `null` (np. `secondarySalary`, `companyLogoUrl`) – czytaj je przez `item.get(...)`.

**No Fluff Jobs** – nie ma publicznego API. Pobieramy na podstawie **indywidualnej pisemnej zgody** No Fluff Jobs z 26.11.2026 (mail w posiadaniu Wojciecha; zgodę można w każdej chwili wycofać). Jej warunki **nie mogą zostać złamane**:

1. maks. 100 zapytań na 5 minut, wysyłanych kolejno, bez równoległego odpytywania – **nie uruchamiaj dwóch scraperów naraz** (także na dwóch komputerach),
2. przy blokadzie albo przekroczeniu limitu przerywamy pobieranie i nie próbujemy go obchodzić (bez ponawiania, proxy, zmiany IP czy User-Agenta),
3. własny User-Agent z nazwą projektu i e-mailem do kontaktu,
4. tylko bieżące oferty (zbiorów historycznych NFJ nie udostępnia) – **ETL i frontend pokazują tylko oferty z ostatniego pobrania** (oferta, której nie było w ostatnim pobraniu, ma starsze `FetchedAt` – wygasła),
5. przy każdej wyświetlanej ofercie źródło „No Fluff Jobs” i link do oryginalnego ogłoszenia (`SourceUrl`), z opisu tylko krótki fragment,
6. bez danych osobowych rekruterów, bez przekazywania ofert dalej (inne serwisy, Google Jobs / dane strukturalne `JobPosting`, LinkedIn) i bez komercyjnego wykorzystania,
7. **po obronie pracy usuwamy wszystkie dane NFJ** (`stg.RawOffers` z `Source='nofluffjobs'` i wszystko, co z nich powstało w `Offers`, `OfferSkills`).

Szczegóły techniczne No Fluff Jobs:

- limit pilnuje `RateLimiter` (`rate_limit.py`): 90 zapytań na 300 s (zapas na opóźnienia sieci – **nie zwiększać do 100**) i co najmniej 3,5 s odstępu (w praktyce maks. 86 zapytań na 5 min). Czasy zapytań są zapisywane w `~/.rynekit-scraper/nofluffjobs-requests.json`, więc limit obowiązuje też między uruchomieniami,
- NFJ zawsze dostaje stałą `DEFAULT_USER_AGENT` z `main.py`, a nie `SCRAPER_USER_AGENT` z `.env` (w `.env.example` jest przykładowy e-mail),
- nagłówek `Content-Type: application/infiniteSearch+json` jest konieczny – bez niego API ignoruje `pageTo` i w kółko zwraca pierwszą stronę,
- `rawSearch` = 22 kategorie z menu „IT” na stronie (`IT_CATEGORIES`); wszystkie pobrane oferty mają `flavors: ["it"]`,
- API zwraca wiersz na każdą lokalizację oferty – stały klucz oferty to `reference` (8 znaków), zapisujemy pierwszy wiersz każdej oferty; link: `https://nofluffjobs.com/pl/job/` + `url`,
- przy pierwszym błędzie HTTP źródło kończy pracę (bez ponawiania, błąd w logu); gdy strona nie przyniesie żadnej nowej oferty, pobieranie kończy się z ostrzeżeniem w logu,
- lista nie zawiera opisu oferty; widełki w `salary` (`type`: `b2b` / `permanent` / `zlecenie` / `intern`, `period`: `Hour` / `Day` / `Month` / `Year`, ok. 30% ofert bez widełek), technologie w `tiles.values` z `type: requirement`. Logo firm (`logo`) nie używamy.
