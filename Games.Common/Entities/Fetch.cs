using Games.Common.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Games.Common.Entities
{
    public class Fetch
    {
        public int Id { get; set; }
        public DateTime Time { get; set; }
        public Scrapers Scraper { get; set; }
        public string RawData { get; set; }
        public bool Processed { get; set; }
    }
}
