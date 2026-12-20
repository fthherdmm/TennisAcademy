using MudBlazor;

namespace KirikkaleTenisAkademi.Web.Layout
{
    /// <summary>Uygulamanın tek MudBlazor teması. Renkler wwwroot/css/app.css içindeki değişkenlerle aynıdır.</summary>
    public static class AppTheme
    {
        private static readonly string[] Body = { "Barlow", "system-ui", "-apple-system", "Segoe UI", "sans-serif" };
        private static readonly string[] Display = { "Barlow Condensed", "Barlow", "system-ui", "sans-serif" };

        public static readonly MudTheme Theme = new()
        {
            PaletteLight = new PaletteLight
            {
                Primary = "#14532D",
                PrimaryContrastText = "#FFFFFF",
                Secondary = "#0B5CAD",
                SecondaryContrastText = "#FFFFFF",
                Tertiary = "#D7F23F",
                TertiaryContrastText = "#12201A",
                Info = "#0B5CAD",
                Success = "#15803D",
                Warning = "#B54708",
                Error = "#B42318",
                Background = "#F5F7F4",
                Surface = "#FFFFFF",
                AppbarBackground = "#FFFFFF",
                AppbarText = "#12201A",
                DrawerBackground = "#FFFFFF",
                TextPrimary = "#12201A",
                TextSecondary = "#56655D",
                ActionDefault = "#56655D",
                Divider = "#E1E7E2",
                LinesDefault = "#E1E7E2",
                LinesInputs = "#B9C4BC",
                TableLines = "#E1E7E2"
            },
            LayoutProperties = new LayoutProperties
            {
                DefaultBorderRadius = "10px",
                AppbarHeight = "64px"
            },
            Typography = new Typography
            {
                Default = new DefaultTypography { FontFamily = Body, FontSize = "1rem", LineHeight = "1.5" },
                H1 = new H1Typography { FontFamily = Display, FontWeight = "700", FontSize = "3rem", LineHeight = "1.05" },
                H2 = new H2Typography { FontFamily = Display, FontWeight = "700", FontSize = "2.4rem", LineHeight = "1.05" },
                H3 = new H3Typography { FontFamily = Display, FontWeight = "700", FontSize = "2rem", LineHeight = "1.1" },
                H4 = new H4Typography { FontFamily = Display, FontWeight = "700", FontSize = "1.6rem", LineHeight = "1.15" },
                H5 = new H5Typography { FontFamily = Body, FontWeight = "700", FontSize = "1.25rem" },
                H6 = new H6Typography { FontFamily = Body, FontWeight = "700", FontSize = "1.1rem" },
                Button = new ButtonTypography { FontFamily = Body, FontWeight = "600", TextTransform = "none", LetterSpacing = "0" },
                Body1 = new Body1Typography { FontFamily = Body, FontSize = "1rem" },
                Body2 = new Body2Typography { FontFamily = Body, FontSize = ".925rem" }
            }
        };
    }
}
