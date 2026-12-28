# SearchOffers – wyszukiwanie ofert (przykładowy przypadek użycia)

Wzorcowy przykład, jak wygląda przypadek użycia w tym projekcie.

| Plik | Rola |
|---|---|
| `SearchOffersQuery.cs` | **Wejście.** Parametry od użytkownika: fraza, tryb pracy, typ umowy, tylko z widełkami, numer i rozmiar strony |
| `SearchOffersHandler.cs` | **Logika.** Buduje zapytanie do bazy, filtruje, sortuje (najnowsze pierwsze), dzieli na strony |
| `OfferListItem.cs` | **Wyjście.** Dane jednej oferty na liście – tylko to, czego potrzebuje frontend. `FromOffer` to wspólna projekcja, używana też przez ulubione |
| `OfferSalaryItem.cs` | Jedna stawka oferty z `OfferSalaries`: typ umowy, widełki, waluta i okres (godzina, miesiąc, rok) |

Przepływ:

```
GET /api/offers?phrase=python   (Api/Endpoints/OffersEndpoints.cs)
        │  tworzy SearchOffersQuery
        ▼
SearchOffersHandler.HandleAsync  (tutaj)
        │  pyta IAppDbContext o oferty
        ▼
PagedResult<OfferListItem>  →  JSON do przeglądarki
```

Dlaczego osobny `OfferListItem`, a nie po prostu `Offer`? Bo encja ma pola, których frontend nie potrzebuje (np. pełny opis, dane techniczne). Zwracamy tylko to, co trzeba.

`Salaries` to lista stawek, po jednej na typ umowy (UoP, B2B, zlecenie, staż). Oferta bez wynagrodzenia ma pustą listę albo stawkę z samym typem umowy, bez kwot (`null`), gdy No Fluff Jobs ukrywa pensję. Typ `null` mają oferty Remote OK, które nie podają rodzaju umowy. Kwoty są takie jak w ogłoszeniu, bez przeliczania.

Filtry `employmentType` i `withSalary` działają razem na tej samej stawce: `B2B` + `withSalary=true` to oferty, które podają kwotę właśnie dla B2B. Oferty bez żadnej stawki nie mają znanego typu umowy, więc filtr typu je pomija.

`Source` (np. `remoteok`, `solidjobs`, `nofluffjobs`) i `SourceUrl` są zawsze w odpowiedzi, bo warunki źródeł wymagają przy każdej wyświetlanej ofercie nazwy źródła i linku do oryginału (`scraper/src/rynekit_scraper/sources/README.md`, „Warunki źródeł”).

Testy: `tests/RynekIT.Application.UnitTests/Offers/SearchOffersHandlerTests.cs`.
