from abc import ABC, abstractmethod
from collections.abc import Iterable

from rynekit_scraper.models import RawOffer


class OfferSource(ABC):
    name: str
    # True dopiero, gdy ostatnie fetch() doszlo do konca listy. Kazde zrodlo ustawia je samo,
    # zeby log w stg.ScrapeRuns nie pokazywal pelnego pobrania, ktorego nie bylo.
    # ETL usuwa oferty NFJ tylko na podstawie pelnych pobran.
    complete: bool = False

    @abstractmethod
    def fetch(self) -> Iterable[RawOffer]:
        raise NotImplementedError
