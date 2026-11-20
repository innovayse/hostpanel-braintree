using System.Net;
using System.Text;
using Innovayse.Hostpanel.Plugins.Braintree.Application;
using Innovayse.Hostpanel.Plugins.Braintree.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Braintree.Domain;

namespace Innovayse.Hostpanel.Plugins.Braintree.Infrastructure;

/// <summary>
/// The checkout page: Braintree's own Drop-in script mounts the payment form, and when the payer submits it the
/// browser is sent back to the host with the payment method nonce, and the device data when it was collected, in the
/// query. The page holds no secret and decides nothing; the client token is meant for the browser, and the payment is
/// charged and settled by the plugin, not by the page. Every value reaches the page as an HTML encoded attribute that
/// a fixed script reads, so no value is ever written into the script. The texts come from the manifest locales.
/// </summary>
internal sealed class BraintreeCheckoutPage : IBraintreeCheckoutPage
{
    /// <summary>
    /// The script of the page. It is fixed text: it reads the client token, the Drop-in options, the return address
    /// and the names of the parameters from the attributes of the main element, and it never builds code from them.
    /// </summary>
    private const string Script = """
        (function () {
          var root = document.getElementById('checkout');
          var button = document.getElementById('pay');
          var failure = document.getElementById('failure');
          function fail() { failure.hidden = false; }
          var options = JSON.parse(root.dataset.options);
          options.authorization = root.dataset.token;
          options.container = '#dropin';
          braintree.dropin.create(options, function (createError, instance) {
            if (createError) { fail(); return; }
            button.disabled = false;
            button.addEventListener('click', function () {
              button.disabled = true;
              instance.requestPaymentMethod(function (requestError, payload) {
                if (requestError) { button.disabled = false; return; }
                var target = new URL(root.dataset.return);
                target.searchParams.set(root.dataset.parameter, payload.nonce);
                if (payload.deviceData) {
                  target.searchParams.set(root.dataset.deviceParameter, payload.deviceData);
                }
                window.location.assign(target.toString());
              });
            });
          });
        }());
        """;

    /// <inheritdoc/>
    public byte[] Render(BraintreeCheckoutView view)
    {
        var text = BraintreeCheckoutTexts.For(view.Language);
        var html = new StringBuilder()
            .Append("<!doctype html><html lang=\"").Append(Encode(text.Language))
            .Append("\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">")
            .Append("<title>").Append(Encode(text.Title)).Append("</title></head><body>")
            .Append("<main id=\"checkout\" data-token=\"").Append(Encode(view.ClientToken))
            .Append("\" data-options=\"").Append(Encode(view.DropInOptions))
            .Append("\" data-return=\"").Append(Encode(view.ReturnUrl))
            .Append("\" data-parameter=\"").Append(Encode(BraintreeNonces.ParameterName))
            .Append("\" data-device-parameter=\"").Append(Encode(BraintreeDeviceData.ParameterName)).Append("\">")
            .Append("<h1>").Append(Encode(text.Title)).Append("</h1><div id=\"dropin\"></div>")
            .Append("<button id=\"pay\" type=\"button\" disabled>").Append(Encode(text.Pay)).Append("</button>")
            .Append("<p id=\"failure\" role=\"alert\" hidden>").Append(Encode(text.Failure)).Append("</p>")
            .Append("</main>");
        if (view.LoadGooglePay)
        {
            html.Append("<script src=\"").Append(BraintreeDropIn.GooglePayScriptUrl).Append("\"></script>");
        }

        html.Append("<script src=\"").Append(BraintreeDropIn.ScriptUrl).Append("\"></script>")
            .Append("<script>").Append(Script).Append("</script></body></html>");
        return Encoding.UTF8.GetBytes(html.ToString());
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
