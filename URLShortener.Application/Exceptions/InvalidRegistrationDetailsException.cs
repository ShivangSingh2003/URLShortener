using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.Exceptions
{
    public class InvalidRegistrationDetailsException(string message) : Exception(message)
    {

    }
}
