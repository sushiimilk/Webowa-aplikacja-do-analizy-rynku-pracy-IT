# features/offers – oferty pracy

| Plik | Co robi |
|---|---|
| `types.ts` | Typy: `OfferListItem` (jedna oferta na liście), `OfferFilters` (fraza, tryb pracy, umowa, tylko z widełkami), `PagedResult` (wynik ze stronami) |
| `api/get-offers.ts` | `getOffers()` – woła `GET /api/offers` z filtrami i numerem strony |
| `utils/new-offer.ts` | Czy oferta jest nowa (opublikowana w ciągu 48 godzin), do odznaki „Nowa” |
| `utils/work-mode.ts` | Polskie nazwy trybów pracy i odczyt trybu z adresu URL |
| `components/OffersPage.tsx` | Strona `/`. Trzyma filtry i numer strony w adresie URL (`?phrase=...&workMode=...&employmentType=...&withSalary=true&page=...`) |
| `components/OfferFiltersForm.tsx` | Formularz: fraza, tryb pracy, umowa i „Tylko z widełkami”, „Szukaj” i „Wyczyść” |
| `components/OffersList.tsx` | Pobiera oferty dla filtrów: ładowanie, błąd, brak wyników, siatka kart, paginacja |
| `api/favorites.ts` | Ulubione: `getFavorites()`, `getFavoriteIds()`, `addFavorite(id)`, `removeFavorite(id)` – `/api/favorites` (tylko dla zalogowanych) |
| `hooks/use-favorite-ids.ts` | `useFavoriteIds()` – które oferty z listy są w ulubionych i `toggle(id)`. Gwiazdka zmienia się od razu, a gdy backend zwróci błąd, wraca do poprzedniego stanu. `enabled: false` dla niezalogowanego |
| `components/FavoriteButton.tsx` | Gwiazdka ☆ / ★ na karcie oferty |
| `components/FavoritesPage.tsx` | Strona `/ulubione`: lista ulubionych ofert. Niezalogowany widzi link do logowania. Kliknięcie ★ usuwa ofertę z listy |
| `components/OfferCard.tsx` | Karta jednej oferty. Gwiazdka ulubionych pokazuje się tylko, gdy rodzic poda `onToggleFavorite` (czyli dla zalogowanych). Pod tytułem stawki (`SalaryList`), a przy ofertach do 48 godzin odznaka „Nowa”. Zawsze z nazwą źródła i linkiem do oryginału (`SourceLink`) – tego wymagają warunki źródeł (`scraper/src/rynekit_scraper/sources/README.md`) |
| `components/OffersPagination.tsx` | Przyciski „Poprzednia / Następna” |

Po stronie backendu odpowiada temu `Application/Offers/SearchOffers` i `Application/Favorites`.

Ulubione są w tej funkcji, a nie w osobnym `features/favorites`, bo pokazują te same karty ofert, a funkcje nie importują z siebie nawzajem. Stan logowania bierzemy z `useAuth()` (`features/auth`) – to jedyny dozwolony wyjątek od tej zasady.

To wzorcowa funkcja – nowe zakładaj, kopiując ten układ.
