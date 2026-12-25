using Microsoft.Extensions.Options;
using URLShortener.Infrastructure;

namespace URLShortener.Api.OptionsSetup
{
    public class JwtOptionsSetup : IConfigureOptions<JwtOptions>
    {
        private readonly IConfiguration _configuration;
        private const string JwtSectionName = "Jwt";
        public JwtOptionsSetup(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void Configure(JwtOptions options)
        {
            _configuration.GetSection(JwtSectionName).Bind(options); 
        }
    }
}
