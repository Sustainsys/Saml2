# Sustainsys.Saml2

The Sustainsys.Saml2 libraries adds SAML2P support to ASP.NET web sites, allowing the web site to act as a SAML2 Service Provider (SP).



## Usage

* Sustainsys.Saml2 is a lower level API and should not be referenced directly by your project.
* Sustainsys.Saml2.AspNetCore2 supports ASP.NET Core. Call `services.AddAuthentication(...).AddSaml2(...)`.
* Sustainsys.Saml2.Owin supports Owin-based security on .NET Framework. Call `app.UseSaml2Authentication(...)`.
* Sustainsys.Saml2.HttpModule supports IIS-hosted applications on .NET Framework. Register the module in `web.config`.
* Sustainsys.Saml2.Mvc supports ASP.NET MVC (not Core) applications on .NET Framework. Configure in `web.config`.
* 

## Documentation

Documentation is available on [https://saml2.sustainsys.com](https://saml2.sustainsys.com)



## Testing

To test your application, you can use our free Dummy SAML Idp at [https://stubidp.sustainsys.com](https://stubidp.sustainsys.com)

