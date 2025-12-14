using Games.Common.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Games.Common.Abstractions
{
    public interface IScraper
    {
        public Scrapers Scraper { get; }
        public int FetchIntervalSeconds { get; }
        public Task<string> Fetch();
        public Task<IEnumerable<Game>> ParseGames(string rawData);
    }

    public enum Scrapers
    {
        LiveScores,
        SuperPlacar,
        Futbolme
    }
}
