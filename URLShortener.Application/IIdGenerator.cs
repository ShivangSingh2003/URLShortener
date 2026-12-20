using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application
{
    public interface IIdGenerator
    {
        public long GenerateNextId();
    }
}
