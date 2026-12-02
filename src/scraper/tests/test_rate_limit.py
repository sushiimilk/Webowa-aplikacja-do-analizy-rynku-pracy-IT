from pathlib import Path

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


def make_limiter(
    clock: FakeClock, min_interval: float = 3.5, state_file: Path | None = None
) -> RateLimiter:
    return RateLimiter(
        max_requests=100,
        window_seconds=300,
        min_interval=min_interval,
        clock=clock.time,
        sleep=clock.sleep,
        state_file=state_file,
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


# --- limit między uruchomieniami (czasy zapytań w pliku) ---


def test_without_state_file_first_request_goes_immediately_and_creates_file(tmp_path):
    clock = FakeClock()
    state_file = tmp_path / "nfj.json"
    make_limiter(clock, state_file=state_file).wait()
    assert clock.sleeps == []
    assert state_file.exists()


def test_second_run_waits_for_window_of_first_run(tmp_path):
    clock = FakeClock()
    state_file = tmp_path / "nfj.json"
    first_run = make_limiter(clock, min_interval=0, state_file=state_file)
    for _ in range(100):
        first_run.wait()

    second_run = make_limiter(clock, min_interval=0, state_file=state_file)
    second_run.wait()
    assert clock.sleeps == [300]


def test_two_limiters_on_one_file_keep_min_interval(tmp_path):
    clock = FakeClock()
    state_file = tmp_path / "nfj.json"
    a = make_limiter(clock, state_file=state_file)
    b = make_limiter(clock, state_file=state_file)
    a.wait()
    b.wait()
    a.wait()
    assert clock.sleeps == [3.5, 3.5]
