# Application/Favorites – ulubione oferty

Zalogowany użytkownik zapisuje oferty, żeby wrócić do nich później. Każdy przypadek użycia bierze id użytkownika z `ICurrentUser` – handler nie dostaje go z zewnątrz, więc nie da się podejrzeć ani zmienić cudzych ulubionych.

| Folder | Co robi | Endpoint |
|---|---|---|
| `AddFavorite/` | Dodaje ofertę do ulubionych. Wynik: `Added`, `AlreadyFavorite` (drugie dodanie nic nie zmienia) albo `OfferNotFound` | `PUT /api/favorites/{offerId}` |
| `RemoveFavorite/` | Usuwa ofertę z ulubionych. Usunięcie oferty, której nie ma w ulubionych, też kończy się sukcesem | `DELETE /api/favorites/{offerId}` |
| `GetFavorites/` | Lista ulubionych ofert, najnowiej dodane pierwsze. Zwraca `OfferListItem` z `Offers/SearchOffers` – ten sam kształt co wyszukiwarka, więc front pokazuje je tą samą kartą | `GET /api/favorites` |
| `GetFavoriteIds/` | Same id ulubionych ofert – front zaznacza nimi gwiazdki na liście ofert bez pobierania całych ofert | `GET /api/favorites/ids` |

`CurrentUserExtensions.RequireUserId()` rzuca wyjątek, gdy nikt nie jest zalogowany. W praktyce to się nie zdarza, bo endpointy mają `.RequireAuthorization()` – wyjątek pilnuje tylko błędu w konfiguracji.

Dodawanie i usuwanie jest *idempotentne*: powtórzenie tej samej operacji daje ten sam stan (np. podwójne kliknięcie gwiazdki nie tworzy duplikatu).

Gdy oferta zniknie z bazy (np. ETL usuwa wygasłe oferty No Fluff Jobs), jej wpisy w ulubionych usuwa baza (kaskada na `FavoriteOffers.OfferId`).
