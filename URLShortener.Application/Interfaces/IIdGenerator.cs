using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.Interfaces
{
    public interface IIdGenerator
    {
        long GenerateNextId();
    }
}
