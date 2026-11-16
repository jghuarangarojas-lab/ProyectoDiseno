using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Infrastructure.Documents;

/// <summary>
/// Genera el comprobante electrónico en formato UBL 2.1 (Invoice) con el resumen
/// SHA-256 del documento y los datos del código QR exigidos por SUNAT.
/// </summary>
public sealed class UblDocumentGenerator : IUblDocumentGenerator
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private readonly CommercialIssuerOptions _issuer;

    public UblDocumentGenerator(IOptions<CommercialIssuerOptions> issuer)
    {
        _issuer = issuer.Value;
    }

    public UblDocument Generate(Venta venta, Comprobante comprobante)
    {
        ArgumentNullException.ThrowIfNull(venta);
        ArgumentNullException.ThrowIfNull(comprobante);

        var body = BuildInvoiceBody(venta, comprobante);
        var digest = ComputeDigest(body);
        var qrData = BuildQrData(venta, comprobante, digest);
        var xml = WrapWithSignature(body, comprobante, digest);

        return new UblDocument(xml, digest, qrData);
    }

    private string BuildInvoiceBody(Venta venta, Comprobante comprobante)
    {
        var xml = new StringBuilder();
        var issueDate = comprobante.FechaEmision;
        var tipoSunat = comprobante.Tipo.ToSunatCode();

        xml.AppendLine("<cbc:UBLVersionID>2.1</cbc:UBLVersionID>");
        xml.AppendLine("<cbc:CustomizationID>2.0</cbc:CustomizationID>");
        xml.AppendLine($"<cbc:ID>{comprobante.NumeroCompleto}</cbc:ID>");
        xml.AppendLine($"<cbc:IssueDate>{issueDate:yyyy-MM-dd}</cbc:IssueDate>");
        xml.AppendLine($"<cbc:IssueTime>{issueDate:HH:mm:ss}</cbc:IssueTime>");
        xml.AppendLine($"<cbc:InvoiceTypeCode>{tipoSunat}</cbc:InvoiceTypeCode>");
        xml.AppendLine($"<cbc:Note>{Escape($"Son: {MontoEnLetras(venta.Total)}")}</cbc:Note>");
        xml.AppendLine($"<cbc:DocumentCurrencyCode>{Escape(_issuer.Moneda)}</cbc:DocumentCurrencyCode>");
        xml.AppendLine("<cbc:LineCountNumeric>" + venta.Detalles.Count.ToString(Culture) + "</cbc:LineCountNumeric>");

        AppendSignatureReference(xml);
        AppendSupplier(xml);
        AppendCustomer(xml, venta);
        AppendTotals(xml, venta);
        AppendLines(xml, venta);

        return xml.ToString();
    }

    private void AppendSignatureReference(StringBuilder xml)
    {
        xml.AppendLine("<cac:Signature>");
        xml.AppendLine($"<cbc:ID>{Escape(_issuer.Ruc)}</cbc:ID>");
        xml.AppendLine("<cac:SignatoryParty>");
        xml.AppendLine("<cac:PartyIdentification>");
        xml.AppendLine($"<cbc:ID>{Escape(_issuer.Ruc)}</cbc:ID>");
        xml.AppendLine("</cac:PartyIdentification>");
        xml.AppendLine("<cac:PartyName>");
        xml.AppendLine($"<cbc:Name>{Escape(_issuer.RazonSocial)}</cbc:Name>");
        xml.AppendLine("</cac:PartyName>");
        xml.AppendLine("</cac:SignatoryParty>");
        xml.AppendLine("<cac:DigitalSignatureAttachment>");
        xml.AppendLine("<cac:ExternalReference>");
        xml.AppendLine($"<cbc:URI>#{Escape(_issuer.Ruc)}</cbc:URI>");
        xml.AppendLine("</cac:ExternalReference>");
        xml.AppendLine("</cac:DigitalSignatureAttachment>");
        xml.AppendLine("</cac:Signature>");
    }

    private void AppendSupplier(StringBuilder xml)
    {
        xml.AppendLine("<cac:AccountingSupplierParty>");
        xml.AppendLine("<cac:Party>");
        xml.AppendLine("<cac:PartyIdentification>");
        xml.AppendLine($"<cbc:ID schemeID=\"6\">{Escape(_issuer.Ruc)}</cbc:ID>");
        xml.AppendLine("</cac:PartyIdentification>");
        xml.AppendLine("<cac:PartyName>");
        xml.AppendLine($"<cbc:Name>{Escape(_issuer.NombreComercial)}</cbc:Name>");
        xml.AppendLine("</cac:PartyName>");
        xml.AppendLine("<cac:PartyLegalEntity>");
        xml.AppendLine($"<cbc:RegistrationName>{Escape(_issuer.RazonSocial)}</cbc:RegistrationName>");
        xml.AppendLine("<cac:RegistrationAddress>");
        xml.AppendLine($"<cbc:ID>{Escape(_issuer.Ubigeo)}</cbc:ID>");
        xml.AppendLine($"<cbc:CityName>{Escape(_issuer.Provincia)}</cbc:CityName>");
        xml.AppendLine($"<cbc:CountrySubentity>{Escape(_issuer.Departamento)}</cbc:CountrySubentity>");
        xml.AppendLine($"<cbc:District>{Escape(_issuer.Distrito)}</cbc:District>");
        xml.AppendLine("<cac:AddressLine>");
        xml.AppendLine($"<cbc:Line>{Escape(_issuer.Direccion)}</cbc:Line>");
        xml.AppendLine("</cac:AddressLine>");
        xml.AppendLine("<cac:Country>");
        xml.AppendLine("<cbc:IdentificationCode>PE</cbc:IdentificationCode>");
        xml.AppendLine("</cac:Country>");
        xml.AppendLine("</cac:RegistrationAddress>");
        xml.AppendLine("</cac:PartyLegalEntity>");
        xml.AppendLine("<cac:Contact>");
        xml.AppendLine($"<cbc:Telephone>{Escape(_issuer.Telefono)}</cbc:Telephone>");
        xml.AppendLine($"<cbc:ElectronicMail>{Escape(_issuer.Email)}</cbc:ElectronicMail>");
        xml.AppendLine("</cac:Contact>");
        xml.AppendLine("</cac:Party>");
        xml.AppendLine("</cac:AccountingSupplierParty>");
    }

    private static void AppendCustomer(StringBuilder xml, Venta venta)
    {
        xml.AppendLine("<cac:AccountingCustomerParty>");
        xml.AppendLine("<cac:Party>");
        xml.AppendLine("<cac:PartyIdentification>");
        xml.AppendLine(
            $"<cbc:ID schemeID=\"{venta.ClienteTipoDoc.ToSunatCode()}\">{Escape(venta.ClienteNumeroDoc ?? "-")}</cbc:ID>");
        xml.AppendLine("</cac:PartyIdentification>");
        xml.AppendLine("<cac:PartyLegalEntity>");
        xml.AppendLine($"<cbc:RegistrationName>{Escape(venta.ClienteNombre)}</cbc:RegistrationName>");
        xml.AppendLine("</cac:PartyLegalEntity>");
        xml.AppendLine("</cac:Party>");
        xml.AppendLine("</cac:AccountingCustomerParty>");
    }

    private void AppendTotals(StringBuilder xml, Venta venta)
    {
        xml.AppendLine("<cac:TaxTotal>");
        xml.AppendLine($"<cbc:TaxAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(venta.Igv)}</cbc:TaxAmount>");
        xml.AppendLine("<cac:TaxSubtotal>");
        xml.AppendLine($"<cbc:TaxableAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(venta.Subtotal)}</cbc:TaxableAmount>");
        xml.AppendLine($"<cbc:TaxAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(venta.Igv)}</cbc:TaxAmount>");
        xml.AppendLine("<cac:TaxCategory>");
        xml.AppendLine("<cbc:ID>S</cbc:ID>");
        xml.AppendLine("<cbc:Percent>18.00</cbc:Percent>");
        xml.AppendLine("<cac:TaxScheme>");
        xml.AppendLine("<cbc:ID>1000</cbc:ID>");
        xml.AppendLine("<cbc:Name>IGV</cbc:Name>");
        xml.AppendLine("<cbc:TaxTypeCode>VAT</cbc:TaxTypeCode>");
        xml.AppendLine("</cac:TaxScheme>");
        xml.AppendLine("</cac:TaxCategory>");
        xml.AppendLine("</cac:TaxSubtotal>");
        xml.AppendLine("</cac:TaxTotal>");

        xml.AppendLine("<cac:LegalMonetaryTotal>");
        xml.AppendLine($"<cbc:LineExtensionAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(venta.Subtotal + venta.DescuentoTotal)}</cbc:LineExtensionAmount>");
        xml.AppendLine($"<cbc:TaxInclusiveAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(venta.Total)}</cbc:TaxInclusiveAmount>");
        xml.AppendLine($"<cbc:AllowanceTotalAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(venta.DescuentoTotal)}</cbc:AllowanceTotalAmount>");
        xml.AppendLine($"<cbc:PayableAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(venta.Total)}</cbc:PayableAmount>");
        xml.AppendLine("</cac:LegalMonetaryTotal>");
    }

    private void AppendLines(StringBuilder xml, Venta venta)
    {
        var index = 1;

        foreach (var detalle in venta.Detalles)
        {
            var valorVenta = Math.Round(detalle.SubtotalItem / 1.18m, 2, MidpointRounding.AwayFromZero);
            var igvLinea = Math.Round(detalle.SubtotalItem - valorVenta, 2, MidpointRounding.AwayFromZero);

            xml.AppendLine("<cac:InvoiceLine>");
            xml.AppendLine($"<cbc:ID>{index.ToString(Culture)}</cbc:ID>");
            xml.AppendLine($"<cbc:InvoicedQuantity unitCode=\"NIU\">{detalle.Cantidad.ToString(Culture)}</cbc:InvoicedQuantity>");
            xml.AppendLine($"<cbc:LineExtensionAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(detalle.SubtotalItem)}</cbc:LineExtensionAmount>");

            xml.AppendLine("<cac:PricingReference>");
            xml.AppendLine("<cac:AlternativeConditionPrice>");
            xml.AppendLine($"<cbc:PriceAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(detalle.PrecioUnitario)}</cbc:PriceAmount>");
            xml.AppendLine("<cbc:PriceTypeCode>01</cbc:PriceTypeCode>");
            xml.AppendLine("</cac:AlternativeConditionPrice>");
            xml.AppendLine("</cac:PricingReference>");

            if (detalle.DescuentoItem > 0m)
            {
                xml.AppendLine("<cac:AllowanceCharge>");
                xml.AppendLine("<cbc:ChargeIndicator>false</cbc:ChargeIndicator>");
                xml.AppendLine("<cbc:AllowanceChargeReasonCode>00</cbc:AllowanceChargeReasonCode>");
                xml.AppendLine("<cbc:AllowanceChargeReason>Descuento mayorista por volumen</cbc:AllowanceChargeReason>");
                xml.AppendLine($"<cbc:Amount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(detalle.DescuentoItem)}</cbc:Amount>");
                xml.AppendLine("</cac:AllowanceCharge>");
            }

            xml.AppendLine("<cac:TaxTotal>");
            xml.AppendLine($"<cbc:TaxAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(igvLinea)}</cbc:TaxAmount>");
            xml.AppendLine("<cac:TaxSubtotal>");
            xml.AppendLine($"<cbc:TaxableAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(valorVenta)}</cbc:TaxableAmount>");
            xml.AppendLine($"<cbc:TaxAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(igvLinea)}</cbc:TaxAmount>");
            xml.AppendLine("<cac:TaxCategory>");
            xml.AppendLine("<cbc:ID>S</cbc:ID>");
            xml.AppendLine("<cbc:Percent>18.00</cbc:Percent>");
            xml.AppendLine("<cbc:TaxExemptionReasonCode>10</cbc:TaxExemptionReasonCode>");
            xml.AppendLine("<cac:TaxScheme>");
            xml.AppendLine("<cbc:ID>1000</cbc:ID>");
            xml.AppendLine("<cbc:Name>IGV</cbc:Name>");
            xml.AppendLine("<cbc:TaxTypeCode>VAT</cbc:TaxTypeCode>");
            xml.AppendLine("</cac:TaxScheme>");
            xml.AppendLine("</cac:TaxCategory>");
            xml.AppendLine("</cac:TaxSubtotal>");
            xml.AppendLine("</cac:TaxTotal>");

            xml.AppendLine("<cac:Item>");
            xml.AppendLine($"<cbc:Description>{Escape(detalle.ProductoNombre)}</cbc:Description>");
            xml.AppendLine("<cac:SellersItemIdentification>");
            xml.AppendLine($"<cbc:ID>{Escape(detalle.Sku)}</cbc:ID>");
            xml.AppendLine("</cac:SellersItemIdentification>");
            xml.AppendLine("</cac:Item>");

            xml.AppendLine("<cac:Price>");
            xml.AppendLine($"<cbc:PriceAmount currencyID=\"{Escape(_issuer.Moneda)}\">{Money(detalle.PrecioUnitario)}</cbc:PriceAmount>");
            xml.AppendLine("</cac:Price>");
            xml.AppendLine("</cac:InvoiceLine>");

            index++;
        }
    }

    private string WrapWithSignature(string body, Comprobante comprobante, string digest) =>
        $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
                 xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
                 xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"
                 xmlns:ds="http://www.w3.org/2000/09/xmldsig#"
                 xmlns:ext="urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2">
          <ext:UBLExtensions>
            <ext:UBLExtension>
              <ext:ExtensionContent>
                <ds:Signature Id="SignatureSP">
                  <ds:SignedInfo>
                    <ds:CanonicalizationMethod Algorithm="http://www.w3.org/TR/2001/REC-xml-c14n-20010315"/>
                    <ds:SignatureMethod Algorithm="http://www.w3.org/2000/09/xmldsig#rsa-sha1"/>
                    <ds:Reference URI="">
                      <ds:Transforms>
                        <ds:Transform Algorithm="http://www.w3.org/2000/09/xmldsig#enveloped-signature"/>
                      </ds:Transforms>
                      <ds:DigestMethod Algorithm="http://www.w3.org/2001/04/xmlenc#sha256"/>
                      <ds:DigestValue>{digest}</ds:DigestValue>
                    </ds:Reference>
                  </ds:SignedInfo>
                  <ds:SignatureValue>{digest}</ds:SignatureValue>
                  <ds:KeyInfo>
                    <ds:X509Data>
                      <ds:X509SubjectName>CN={Escape(_issuer.RazonSocial)}, O={Escape(_issuer.RazonSocial)}, C=PE</ds:X509SubjectName>
                    </ds:X509Data>
                  </ds:KeyInfo>
                </ds:Signature>
              </ext:ExtensionContent>
            </ext:UBLExtension>
          </ext:UBLExtensions>
        {body}</Invoice>
        """;

    private string BuildQrData(Venta venta, Comprobante comprobante, string digest) =>
        string.Join("|",
            _issuer.Ruc,
            comprobante.Tipo.ToSunatCode(),
            comprobante.Serie,
            comprobante.NumeroCorrelativo.ToString(Culture),
            Money(venta.Igv),
            Money(venta.Total),
            comprobante.FechaEmision.ToString("yyyy-MM-dd", Culture),
            venta.ClienteTipoDoc.ToSunatCode(),
            venta.ClienteNumeroDoc ?? "-",
            digest) + "|";

    private static string ComputeDigest(string body)
    {
        var bytes = Encoding.UTF8.GetBytes(body);
        var hash = SHA256.HashData(bytes);
        return Convert.ToBase64String(hash);
    }

    private static string Money(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.00", Culture);

    private static string Escape(string? value) => System.Security.SecurityElement.Escape(value ?? string.Empty);

    private static string MontoEnLetras(decimal total)
    {
        var enteros = (long)Math.Floor(total);
        var centimos = (int)Math.Round((total - enteros) * 100, 0, MidpointRounding.AwayFromZero);
        return $"{enteros} CON {centimos:00}/100 SOLES";
    }
}
