using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO.Hashing;

namespace Games.Common.Entities
{
    public class GameWithGlobalId : Game
    {
        private string? _hashedGlobalId = null;
        public string? HashedGlobalId
        {
            get => _hashedGlobalId;
            set => _hashedGlobalId = value;
        }

        private string? _globalId;
        public string? GlobalId
        {
            get { return _globalId; }
            set
            {
                if (value == null)
                {
                    _globalId = null;
                    _hashedGlobalId = null;
                    return;
                }

                _globalId = value;
                
                byte[] inputBytes = Encoding.UTF8.GetBytes(value);
                byte[] hashBytes = XxHash64.Hash(inputBytes); //non-cryptographic hash, optimized for speed/indexing
                string base64 = Convert.ToBase64String(hashBytes);
                _hashedGlobalId = base64;
            }
        }
    }
}
