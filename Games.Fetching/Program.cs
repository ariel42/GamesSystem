using Games.Common.Abstractions;
using Games.Common.Entities;
using Games.Common.GamesDB;
using Games.WebScrapers;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Games.Fetching
{
    //This fetching project uses Sqlite as the database for simplicity, so it is easy to set up and run.
    //In a real production project we will push the fetches into a queue system (e.g. RabbitMQ).
    //However this project still demonstrates the decoupling of fetching and parsing processes:
    //The fetchers run in this process and store the fetches in a database or a message queue,
    //the parsing works independently in a separate process (or even a separate machine) and reads and processes them from there at its own pace.

    internal class Program
    {
        private static Queue<IScraper> scrapersQueue = new Queue<IScraper>();
        private static int secondsCounter = 0;

        static async Task Main(string[] args)
        {
            Console.WriteLine("Fetching Process Started\n");

            // load all the available scrapers dynamically - that implement IScraper - from the Scrapers assembly
            var scrapersAssembly = Assembly.GetAssembly(typeof(ScrapersFactory)); //a known type from the Scrapers project to locate the assembly
            var scrapers = scrapersAssembly.GetTypes()
                .Where(t => typeof(IScraper).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                .Select(t => (IScraper)Activator.CreateInstance(t))
                .OrderBy(s => s.FetchIntervalSeconds) //for the fetch loop order
                .ToList();

            foreach (var scraper in scrapers)
            {
                _ = RunAndProcessFetcher(scraper); //no need to wait for the first run of each scraper, fire and forget
                scrapersQueue.Enqueue(scraper);
            }

            await RunFetchersLoop(); //start the loop
        }

        private static async Task RunFetchersLoop()
        {
            while (true)
            {
                var nextScraper = scrapersQueue.Peek();
                var secondsToWait = nextScraper.FetchIntervalSeconds - (secondsCounter % nextScraper.FetchIntervalSeconds);
                Console.WriteLine($"Waiting {secondsToWait} seconds to run scraper {nextScraper.Scraper}");
                await Task.Delay(secondsToWait * 1000);

                secondsCounter += secondsToWait;
                scrapersQueue.Dequeue();
                scrapersQueue.Enqueue(nextScraper); // Re-enqueue to maintain the cycle

                _ = RunAndProcessFetcher(nextScraper); //fire and forget
            }
        }

        private static async Task RunAndProcessFetcher(IScraper scraper)
        {
            try
            {
                Console.WriteLine($"Current seconds count: {secondsCounter}, running scraper {scraper.Scraper}");
                var rawData = await scraper.Fetch();

                using var context = new GamesDbContext();
                Fetch fetch = new()
                {
                    Time = DateTime.UtcNow,
                    Scraper = scraper.Scraper,
                    RawData = rawData.Substring(0, 100) //enough for demo purposes
                };
                context.Fetches.Add(fetch);
                context.SaveChanges();
                Console.WriteLine($"Saved fetch from scraper {scraper.Scraper} to database, fetchId: {fetch.Id}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching or saving data from scraper {scraper.Scraper}: {ex.Message}");
            }
        }
    }
}