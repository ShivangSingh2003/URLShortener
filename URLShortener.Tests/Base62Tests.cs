using URLShortener.Application;

namespace URLShortener.Tests
{
    public class Base62Tests
    {
        [Theory]
        [InlineData(0, "0")]
        [InlineData(62, "10")]
        [InlineData(61, "z")]
        [InlineData(63, "11")]
        [InlineData(9, "9")]
        [InlineData(10, "A")]
        [InlineData(35, "Z")]
        [InlineData(36, "a")]
        [InlineData(3843, "zz")]
        [InlineData(3844, "100")]
        public void Encode_ReturnsExpectedBase62Value(long value, string expected)
        {
            Assert.Equal(expected, Base62.Encode(value));
        }

        [Theory]
        [InlineData("", -1)]
        [InlineData(null, -1)]
        [InlineData("ab-c", -1)]
        [InlineData("zzzzzzzzzzzz", -1)]
        [InlineData("0", 0)]
        [InlineData("10", 62)]
        [InlineData("z", 61)]
        [InlineData("AzL8n0Y58m7", long.MaxValue)]   // largest valid
        [InlineData("AzL8n0Y58m8", -1)]
        public void Decode_ReturnsExpectedValue(string? value, long expected)
        {
            Assert.Equal(expected, Base62.Decode(value!));
        }

        [Fact]
        public void Decode_EncodedMaximumLongValue_RoundTrips()
        {
            string encoded = Base62.Encode(long.MaxValue);

            Assert.Equal(long.MaxValue, Base62.Decode(encoded));
        }

        [Fact]
        public void Encode_NegativeValue_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Base62.Encode(-1));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(61)]
        [InlineData(62)]
        [InlineData(3844)]
        [InlineData(long.MaxValue)]
        public void Decode_OfEncode_ReturnsOriginal(long value)
        {
            Assert.Equal(value, Base62.Decode(Base62.Encode(value)));
        }
    }
}
