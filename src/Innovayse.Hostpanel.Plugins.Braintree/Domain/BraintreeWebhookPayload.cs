using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Innovayse.Hostpanel.Plugins.Braintree.Domain;

/// <summary>
/// Reads a verified <c>bt_payload</c>: base64 text of an XML <c>notification</c> with a <c>kind</c> and a
/// <c>subject</c>. The XML reader refuses a document type declaration, never resolves an external entity and bounds the
/// document size, so a payload cannot make the plugin read files or expand entities.
/// </summary>
internal static class BraintreeWebhookPayload
{
    /// <summary>
    /// The most characters the XML document may hold.
    /// </summary>
    private const long MaxDocumentCharacters = 256 * 1024;

    /// <summary>
    /// The name of the root element of a notification.
    /// </summary>
    private const string NotificationElement = "notification";

    /// <summary>
    /// The name of the element that holds the kind of a notification.
    /// </summary>
    private const string KindElement = "kind";

    /// <summary>
    /// The name of the element that holds what a notification is about.
    /// </summary>
    private const string SubjectElement = "subject";

    /// <summary>
    /// The name of the element of a transaction inside the subject.
    /// </summary>
    private const string TransactionElement = "transaction";

    /// <summary>
    /// The name of the element that holds the order id of a transaction.
    /// </summary>
    private const string OrderIdElement = "order-id";

    /// <summary>
    /// Reads a payload that has passed <see cref="BraintreeWebhookSignature"/>.
    /// </summary>
    /// <param name="payload">The verified <c>bt_payload</c>.</param>
    /// <returns>The notification, or <see langword="null"/> when the payload is not a readable notification.</returns>
    public static BraintreeWebhookNotification? Parse(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        try
        {
            var xml = Encoding.UTF8.GetString(
                Convert.FromBase64String(payload.Replace("\n", string.Empty, StringComparison.Ordinal)));
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxDocumentCharacters,
            };
            using var text = new StringReader(xml);
            using var reader = XmlReader.Create(text, settings);
            var root = XDocument.Load(reader).Root;
            if (root is null || root.Name.LocalName != NotificationElement)
            {
                return null;
            }

            var kind = root.Element(KindElement)?.Value.Trim();
            if (string.IsNullOrEmpty(kind))
            {
                return null;
            }

            var orderId = root.Element(SubjectElement)?
                .Descendants(TransactionElement)
                .FirstOrDefault()?
                .Element(OrderIdElement)?
                .Value
                .Trim();
            return new BraintreeWebhookNotification(kind, string.IsNullOrEmpty(orderId) ? null : orderId);
        }
        catch (FormatException)
        {
            return null;
        }
        catch (XmlException)
        {
            return null;
        }
    }
}
