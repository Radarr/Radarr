using System;
using System.IO;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Authentication;
using NzbDrone.Core.Configuration;

namespace Radarr.Http.Frontend.Mappers
{
    public class LoginHtmlMapper : HtmlMapperBase
    {
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly IConfigFileProvider _configFileProvider;

        public LoginHtmlMapper(IAppFolderInfo appFolderInfo,
                               IDiskProvider diskProvider,
                               Lazy<ICacheBreakerProvider> cacheBreakProviderFactory,
                               IConfigFileProvider configFileProvider,
                               Logger logger)
            : base(diskProvider, configFileProvider, cacheBreakProviderFactory, logger)
        {
            _appFolderInfo = appFolderInfo;
            _configFileProvider = configFileProvider;
        }

        protected override string FolderPath => Path.Combine(_appFolderInfo.StartUpFolder, _configFileProvider.UiFolder);
        protected override string HtmlPath => Path.Combine(FolderPath, "login.html");

        protected override string MapPath(string resourceUrl)
        {
            return HtmlPath;
        }

        public override bool CanHandle(string resourceUrl)
        {
            return resourceUrl.StartsWith("/login");
        }

        protected override string GetHtmlText()
        {
            var html = base.GetHtmlText();
            var theme = _configFileProvider.Theme;
            var authMethod = _configFileProvider.AuthenticationMethod.ToString().ToLowerInvariant();
            var oidcProviderName = _configFileProvider.OidcProviderName;

            if (string.IsNullOrWhiteSpace(oidcProviderName))
            {
                oidcProviderName = "OpenID Connect";
            }

            if (_configFileProvider.AuthenticationMethod == AuthenticationType.Oidc &&
                !_configFileProvider.IsOidcConfigured())
            {
                authMethod += " oidc-misconfigured";
            }

            html = html.Replace("_THEME_", theme);
            html = html.Replace("_AUTH_METHOD_", authMethod);
            html = html.Replace("__OIDC_PROVIDER_NAME__", oidcProviderName);

            return html;
        }
    }
}
