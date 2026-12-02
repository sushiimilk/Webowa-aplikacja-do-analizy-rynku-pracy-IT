from rynekit_scraper.rate_limit import RateLimiter


class FakeClock:
    """Udawany zegar: sleep() nie czeka naprawdę, tylko przesuwa czas."""

    def __init__(self) -> None:
        self.now = 1_000_000.0
        self.sleeps: list[float] = []

    def time(self) -> float:
        return self.now

    def sleep(self, seconds: float) -> None:
        self.sleeps.append(seconds)
        self.now += seconds


def make_limiter(clock: FakeClock, min_interval: float = 3.5) -> RateLimiter:
    return RateLimiter(
        max_requests=100,
        window_seconds=300,
        min_interval=min_interval,
        clock=clock.time,
        sleep=clock.sleep,
    )


def test_first_request_goes_immediately():
    clock = FakeClock()
    make_limiter(clock).wait()
    assert clock.sleeps == []


def test_waits_min_interval_between_requests():
    clock = FakeClock()
    limiter = make_limiter(clock)
    limiter.wait()
    clock.now += 1.0  # samo zapytanie trwało 1 s
    limiter.wait()
    assert clock.sleeps == [2.5]


def test_never_more_than_100_requests_in_5_minutes():
    clock = FakeClock()
    limiter = make_limiter(clock, min_interval=0)
    sent = []
    for _ in range(250):
        limiter.wait()
        sent.append(clock.now)
    for i in range(len(sent) - 100):
        assert sent[i + 100] - sent[i] >= 300
