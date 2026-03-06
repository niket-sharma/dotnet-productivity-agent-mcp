using System.Web.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Owin;

namespace LegacyApi
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            var config = new HttpConfiguration();

            // Enable [Route("...")] attribute routing on controllers
            config.MapHttpAttributeRoutes();

            // Serialize enums as strings (e.g. "Active" not 0)
            config.Formatters.JsonFormatter.SerializerSettings.Converters
                .Add(new StringEnumConverter());
            config.Formatters.JsonFormatter.SerializerSettings.Formatting
                = Formatting.Indented;

            app.UseWebApi(config);
        }
    }
}
