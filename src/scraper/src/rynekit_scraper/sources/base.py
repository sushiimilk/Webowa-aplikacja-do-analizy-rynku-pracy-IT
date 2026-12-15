from abc import ABC, abstractmethod
from collections.abc import Iterable

from rynekit_scraper.models import RawOffer


class OfferSource(ABC):
    name: str
    # False, gdy ostatnie fetch() skonczylo sie przed koncem listy (np. bezpiecznik stronicowania).
    # ETL usuwa oferty NFJ tylko na podstawie pelnych pobran.
    complete: bool = True
    
    @abstractmethod
    def fetch(self) -> Iterable[RawOffer]:
        raise NotImplementedError
