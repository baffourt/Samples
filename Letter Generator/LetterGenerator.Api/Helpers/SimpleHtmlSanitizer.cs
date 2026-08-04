using System;
using System.Text.RegularExpressions;

namespace LetterGenerator.Api.Helpers
{
    // Minimal HTML sanitizer: removes <script> and iframe elements,
    // strips event handler attributes (on*), and javascript: URIs.
    // At runtime, prefers Ganss.XSS.HtmlSanitizer if available via reflection.
    public static class SimpleHtmlSanitizer
    {
        private static readonly Regex ScriptTagRegex = new(@"<script[\s\S]*?>[\s\S]*?</script>", RegexOptions.IgnoreCase);
        private static readonly Regex IframeTagRegex = new(@"<iframe[\s\S]*?>[\s\S]*?</iframe>", RegexOptions.IgnoreCase);
        private static readonly Regex OnEventAttrRegex = new(@"\s+on[^\s=]+=(?:'[\s\S]*?'|""[\s\S]*?"")", RegexOptions.IgnoreCase);
        private static readonly Regex JavascriptUriRegex = new(@"javascript:\s*", RegexOptions.IgnoreCase);

        public static string Sanitize(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            try
            {
                var htmlSanitizerType = Type.GetType("Ganss.XSS.HtmlSanitizer, Ganss.XSS");
                if (htmlSanitizerType != null)
                {
                    var sanitizer = Activator.CreateInstance(htmlSanitizerType);
                    var method = htmlSanitizerType.GetMethod("Sanitize", new[] { typeof(string) });
                    if (method != null && sanitizer != null)
                    {
                        var sanitized = method.Invoke(sanitizer, new object[] { input }) as string;
                        if (sanitized != null) return sanitized;
                    }
                }
            }
            catch
            {
            }

            var output = ScriptTagRegex.Replace(input, string.Empty);
            output = IframeTagRegex.Replace(output, string.Empty);
            output = OnEventAttrRegex.Replace(output, string.Empty);
            output = JavascriptUriRegex.Replace(output, string.Empty);

            return output;
        }
    }
}
