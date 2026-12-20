using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.Exceptions
{
    public class InvalidUrlException(string message) : Exception(message)
    {

    }
}
