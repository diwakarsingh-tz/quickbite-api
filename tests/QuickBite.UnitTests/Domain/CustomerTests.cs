using QuickBite.Domain.Customers;

namespace QuickBite.UnitTests.Domain;

public sealed class CustomerTests
{
    [Fact]
    public void US09_Email_is_trimmed_and_lower_cased_so_case_never_distinguishes_customers()
    {
        Assert.Equal(Email.Create("asha@example.com"), Email.Create("  Asha@EXAMPLE.com "));
        Assert.Equal("asha@example.com", Email.Create("Asha@Example.com").Value);
    }

    [Theory]
    [InlineData("asha@example.com", true)]
    [InlineData("asha.rao+food@mail.example.in", true)]
    [InlineData("not-an-email", false)]
    [InlineData("asha@", false)]
    [InlineData("@example.com", false)]
    [InlineData("asha rao@example.com", false)]
    [InlineData("Asha <asha@example.com>", false)]
    [InlineData("", false)]
    public void US09_Email_validity(string candidate, bool expected) => Assert.Equal(expected, Email.IsValid(candidate));

    [Fact]
    public void US09_Email_longer_than_254_characters_is_invalid() =>
        Assert.False(Email.IsValid(new string('a', 64) + "@" + new string('b', 186) + ".com")); // 255 chars

    [Theory]
    [InlineData("9876543210", true)]
    [InlineData("987654321", false)]
    [InlineData("98765432100", false)]
    [InlineData("98765 4321", false)]
    [InlineData("+919876543", false)]
    [InlineData("٩٨٧٦٥٤٣٢١٠", false)] // Arabic-Indic digits: not ASCII digits
    public void US09_Phone_number_is_exactly_10_ascii_digits(string phone, bool expected) =>
        Assert.Equal(expected, Customer.IsValidPhoneNumber(phone));

    [Fact]
    public void US09_Register_records_joined_time() =>
        Assert.Equal(TestData.Now, TestData.Customer().JoinedAt);
}
