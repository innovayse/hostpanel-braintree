using System.Net;
using System.Text;
using Innovayse.Hostpanel.Plugins.Braintree.Application;
using Innovayse.Hostpanel.Plugins.Braintree.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

/// <summary>
/// The checkout page: Braintree's own Drop-in script mounts the card form, and when the payer submits it the browser is
/// sent back to the host with the payment method nonce in the query. The page holds no secret and decides nothing; the
/// client token is meant for the browser, and the payment is charged and settled by the plugin, not by the page. Every
/// value reaches the page as an HTML encoded attribute that a fixed script reads, so no value is ever written into the
/// script.
/// </summary>
internal sealed class BraintreeCheckoutPage : IBraintreeCheckoutPage
{
    /// <summary>
    /// The address of the Drop-in script, pinned to one released version. Braintree publishes no integrity hash for it,
    /// so the version is the pin and a newer one is a deliberate change.
    /// </summary>
    public const string DropInScriptUrl = "https://js.braintreegateway.com/web/dropin/1.43.0/js/dropin.min.js";

    /// <summary>
    /// The language used when the host's is not one the page has texts for.
    /// </summary>
    private const string DefaultLanguage = "en";

    /// <summary>
    /// The script of the page. It is fixed text: it reads the client token, the return address and the name of the
    /// parameter from the attributes of the main element, and it never builds code from them.
    /// </summary>
    private const string Script = """
        (function () {
          var root = document.getElementById('checkout');
          var button = document.getElementById('pay');
          var failure = document.getElementById('failure');
          function fail() { failure.hidden = false; }
          braintree.dropin.create(
            { authorization: root.dataset.token, container: '#dropin' },
            function (createError, instance) {
              if (createError) { fail(); return; }
              button.disabled = false;
              button.addEventListener('click', function () {
                button.disabled = true;
                instance.requestPaymentMethod(function (requestError, payload) {
                  if (requestError) { button.disabled = false; return; }
                  var target = new URL(root.dataset.return);
                  target.searchParams.set(root.dataset.parameter, payload.nonce);
                  window.location.assign(target.toString());
                });
              });
            });
        }());
        """;

    /// <summary>
    /// The texts of the page by language.
    /// </summary>
    private static readonly Dictionary<string, (string Title, string Pay, string Failure)> Texts = new()
    {
        ["en"] = ("Pay by card", "Pay", "The card form could not be loaded. Reload the page and try again."),
        ["ru"] = ("Оплата картой", "Оплатить", "Не удалось загрузить форму карты. Обновите страницу и повторите."),
        ["hy"] = ("Վճարում քարտով", "Վճարել", "Քարտի ձևը չհաջողվեց բեռնել։ Թարմացրեք էջը և կրկին փորձեք։"),
    };

    /// <inheritdoc/>
    public byte[] Render(BraintreeCheckoutView view)
    {
        var code = view.Language.Length >= 2 ? view.Language[..2].ToLowerInvariant() : string.Empty;
        var language = Texts.ContainsKey(code) ? code : DefaultLanguage;
        var text = Texts[language];
        var html = new StringBuilder()
            .Append("<!doctype html><html lang=\"").Append(Encode(language))
            .Append("\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">")
            .Append("<title>").Append(Encode(text.Title)).Append("</title></head><body>")
            .Append("<main id=\"checkout\" data-token=\"").Append(Encode(view.ClientToken))
            .Append("\" data-return=\"").Append(Encode(view.ReturnUrl))
            .Append("\" data-parameter=\"").Append(Encode(BraintreeNonces.ParameterName)).Append("\">")
            .Append("<h1>").Append(Encode(text.Title)).Append("</h1><div id=\"dropin\"></div>")
            .Append("<button id=\"pay\" type=\"button\" disabled>").Append(Encode(text.Pay)).Append("</button>")
            .Append("<p id=\"failure\" role=\"alert\" hidden>").Append(Encode(text.Failure)).Append("</p>")
            .Append("</main><script src=\"").Append(DropInScriptUrl).Append("\"></script>")
            .Append("<script>").Append(Script).Append("</script></body></html>")
            .ToString();
        return Encoding.UTF8.GetBytes(html);
    }

    /// <summary>
    /// Encodes a value for an HTML text or a double quoted attribute.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The encoded value.</returns>
    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }
}
