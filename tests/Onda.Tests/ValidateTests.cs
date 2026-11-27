using Xunit;

namespace Onda.Tests;

public class ValidateTests
{
    [Fact]
    public void WinFormsWrapper_UsesCoreRules()
    {
        Assert.True(OndaValidate.Tckn("10000000146"));
        Assert.Equal("TR33 0006 1005 1978 6457 8413 26", OndaValidate.FormatIban("TR330006100519786457841326"));
    }

    [Theory]
    [InlineData("10000000146", true)]
    [InlineData(" 10000000146 ", true)]   // baştaki/sondaki boşluk kırpılır
    [InlineData("10000000147", false)]    // 11. hane yanlış
    [InlineData("10000000156", false)]    // 10. hane yanlış
    [InlineData("01234567890", false)]    // sıfırla başlayamaz
    [InlineData("1000000014", false)]     // 10 hane
    [InlineData("1000000014a", false)]
    [InlineData("", false)]
    public void Tckn(string value, bool expected) => Assert.Equal(expected, OndaRules.Tckn(value));

    [Theory]
    [InlineData("1234567890", true)]
    [InlineData("9876543217", true)]
    [InlineData("1234567891", false)]
    [InlineData("123456789", false)]
    [InlineData("12345678901", false)]
    [InlineData("12345abcde", false)]
    public void Vkn(string value, bool expected) => Assert.Equal(expected, OndaRules.Vkn(value));

    [Theory]
    [InlineData("TR330006100519786457841326", true)]
    [InlineData("tr33 0006 1005 1978 6457 8413 26", true)]   // küçük harf ve boşluk kabul
    [InlineData("GB82WEST12345698765432", true)]             // TR dışı IBAN (22 karakter)
    [InlineData("TR330006100519786457841327", false)]        // kontrol hatası
    [InlineData("TR33000610051978645784132", false)]         // TR için 26 karakter şart
    [InlineData("1233000610051978645784132", false)]         // ülke kodu harf olmalı
    [InlineData("", false)]
    public void Iban(string value, bool expected) => Assert.Equal(expected, OndaRules.Iban(value));

    [Fact]
    public void FormatIban_GroupsByFour() =>
        Assert.Equal("TR33 0006 1005 1978 6457 8413 26", OndaRules.FormatIban("tr330006100519786457841326"));

    [Theory]
    [InlineData("0532 123 45 67", "5321234567")]
    [InlineData("+90 (532) 123-45-67", "5321234567")]
    [InlineData("5321234567", "5321234567")]
    [InlineData("905321234567", "5321234567")]
    public void PhoneDigits_NormalizesToTenDigits(string value, string expected) =>
        Assert.Equal(expected, OndaRules.PhoneDigits(value));

    [Theory]
    [InlineData("0532 123 45 67", true)]
    [InlineData("0212 555 11 22", true)]    // sabit hat
    [InlineData("0612 555 11 22", false)]   // 6 ile başlayan alan kodu yok
    [InlineData("0532 123 45", false)]
    public void Phone(string value, bool expected) => Assert.Equal(expected, OndaRules.Phone(value));

    [Fact]
    public void FormatPhone_TurkishLayout() =>
        Assert.Equal("0 (532) 123 45 67", OndaRules.FormatPhone("+905321234567"));

    [Fact]
    public void FormatPhone_InvalidIsUntouched() =>
        Assert.Equal("12345", OndaRules.FormatPhone("12345"));

    [Theory]
    [InlineData("ali@ornek.com", true)]
    [InlineData(" ali.veli@ornek.com.tr ", true)]
    [InlineData("ali@ornek", false)]
    [InlineData("ali ornek.com", false)]
    [InlineData("@ornek.com", false)]
    public void Email(string value, bool expected) => Assert.Equal(expected, OndaRules.Email(value));
}
