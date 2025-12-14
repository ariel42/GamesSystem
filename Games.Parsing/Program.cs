using Games.Common.Entities;
using Games.Common.GamesDB;
using Games.WebScrapers;

namespace Games.Parsing
{
    //This parsing project uses SQLite as the database for simplicity, so it is easy to set up and run.
    //In a real production project we will pull the fetches from a queue system (e.g. RabbitMQ).
    //However this project still demonstrates the decoupling of fetching and parsing processes:
    //the fetchers work independently in a separate process (or even a separate machine) and store the fetches in a database or a message queue,
    //this parsing process reads and processes them from there at its own pace.

    internal class Program
    {
        // can be configured from appsettings:
        private static readonly int NUM_PARSERS = 3;
        private static readonly int SECONDS_AFTER_NULL_FETCH = 1;

        private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(NUM_PARSERS);
        private static readonly ScrapersFactory scrapersFactory = new();

        private static int lastFetchIdRead = 0;
        private static object lastFetchIdReadLocker = new object();
        private static object loopLocker = new object();

        static void Main(string[] args)
        {
            Console.WriteLine("Parsing Process Started\n");

            using var context = new GamesDbContext();
            var firstFetchToParse = context.Fetches
                .Where(f => !f.Processed)
                .OrderBy(f => f.Id)
                .FirstOrDefault();

            if (firstFetchToParse != null)
            {
                lastFetchIdRead = firstFetchToParse.Id - 1;
            }
            else
            {
                var lastFetchesId = context.Fetches.Max(x => (int?)x.Id);
                lastFetchIdRead = lastFetchesId ?? 0;
            }

            RunParsingLoop();
        }

        static void RunParsingLoop()
        {
            while (true)
            {
                lock (loopLocker)
                {
                    _semaphore.Wait();
                    var currentLastId = lastFetchIdRead;
                    var freeSlots = _semaphore.CurrentCount;

                    for (int i = 0; i <= freeSlots; i++) //use all available slots by generating increasing fetchIds
                    {
                        var threadFetchId = currentLastId + 1 + i;
                        _ = Task.Run(async () =>
                        {
                            Fetch? fetch = null;
                            try
                            {
                                fetch = await ParseOneFetch(threadFetchId);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error in parsing task for fetchId {threadFetchId}: {ex.Message}");
                            }
                            finally
                            {
                                if (fetch == null)
                                {
                                    await Task.Delay(SECONDS_AFTER_NULL_FETCH * 1000);
                                }

                                _semaphore.Release();
                            }
                        });

                        if (i < freeSlots) //the first one was already waited before entering the lock
                        {
                            _semaphore.Wait();
                        }
                    }
                }
            }
        }

        static async Task<Fetch?> ParseOneFetch(int fetchId)
        {
            Fetch? fetch = null;
            {
                try
                {
                    using var context = new GamesDbContext();
                    fetch = context.Fetches
                        .Where(f => f.Id >= fetchId)
                        .FirstOrDefault();
                }

                catch (Exception ex)
                {
                    Console.WriteLine($"Error reading from database, fetchId={fetchId}: {ex.Message}");
                }
            }

            if (fetch == null)
            {
                return null;
            }

            try
            {
                lock (lastFetchIdReadLocker)
                {
                    if (fetch.Id > lastFetchIdRead)
                    {
                        lastFetchIdRead = fetch.Id;
                    }
                }

                if (fetch.Processed)
                {
                    return fetch;
                }

                //use the appropriate scraper via the IScraper abstraction to parse the fetch raw data
                var scraper = scrapersFactory.Build(fetch);
                var games = await scraper.ParseGames(fetch.RawData);
                foreach (var game in games)
                {
                    HandleGameSaving(game, fetch);
                }

                return fetch;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing data from fetchId {fetch.Id} or saving it: {ex.Message}");
                return null;
            }
        }

        private static void HandleGameSaving(Game game, Fetch fetch)
        {
            GameWithGlobalId gameWithGlobalId = new()
            {
                AwayTeam = game.AwayTeam,
                HomeTeam = game.HomeTeam,
                Competition = game.Competition,
                Sport = game.Sport,
                StartTime = game.StartTime,
                GlobalId = GenerateGameIdentifier(game)
            };

            using var context = new GamesDbContext();
            var existingGame = context.Games
                .Where(g => g.HashedGlobalId == gameWithGlobalId.HashedGlobalId)
                .FirstOrDefault();
            if (existingGame == null)
            {
                context.Games.Add(gameWithGlobalId);
            }

            context.Fetches.Attach(fetch);
            fetch.Processed = true;

            context.SaveChanges();

            if (existingGame == null)
            {
                //TODO: in a real production project we will use Redis for caching, so here we will invalidate the games table cache
                Console.WriteLine($"GameId {gameWithGlobalId.Id} was parsed and saved successfully:");
            }
            else
            {
                Console.WriteLine($"Game already exists in database (Id {existingGame.Id}), not adding duplicate:");
            }
            Console.WriteLine($"{gameWithGlobalId.Sport} - {gameWithGlobalId.Competition} - {gameWithGlobalId.HomeTeam} vs. {gameWithGlobalId.AwayTeam}, at {gameWithGlobalId.StartTime}\n");
        }

        private static string GenerateGameIdentifier(Game game)
        {
            var normalizedGameTime = GetGameNormalizedTime(game);

            // team with lexicographically lower name always goes first
            var firstTeam = game.HomeTeam.CompareTo(game.AwayTeam) <= 0 ? game.HomeTeam : game.AwayTeam;
            var secondTeam = firstTeam == game.HomeTeam ? game.AwayTeam : game.HomeTeam;

            var gameIdentifier =
                $"{game.Sport}-{game.Competition}-{firstTeam}-vs-{secondTeam}-{normalizedGameTime:yyyyMMddHHmm}"
                .ToLower();
            return gameIdentifier;
        }

        private static DateTime GetGameNormalizedTime(Game game)
        {
            int roundedHour = (game.StartTime.Hour / 2) * 2; //rounding to the lowest 2 hours
            var normalizedGameTime = new DateTime(game.StartTime.Year, game.StartTime.Month, game.StartTime.Day, roundedHour, 0, 0);
            return normalizedGameTime;
        }
    }
}
