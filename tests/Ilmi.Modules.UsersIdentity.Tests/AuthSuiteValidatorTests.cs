using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Xunit.Abstractions;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>Input rules of the Login, Registration and OTP commands, tested on the real FluentValidation validators (no database).</summary>
public class AuthSuiteValidatorTests(ITestOutputHelper output)
{
    private static readonly string[] BadEmails = [null!, "", "   ", "no-at-sign", "a@b", "a b@example.com", "@example.com", "user@@example.com", "user@example"];

    private static RequestRegistrationCommand Form(
        string first = "Sara", string last = "Alharbi", string email = "sara@example.com", short country = 1, string mobile = "512345678",
        DateOnly? dob = null, Gender? gender = Gender.Female, string language = "en", bool terms = true) =>
        new(first, last, email, country, mobile, dob ?? new DateOnly(1990, 5, 20), gender, true, null, language, terms);

    private string Check(FluentValidation.Results.ValidationResult r) =>
        r.IsValid ? "valid" : "invalid: " + string.Join(" | ", r.Errors.Select(e => e.ErrorMessage));

    // ------------------------------------------------------------------------------------------------ login
    [Fact(DisplayName = "LOG-001 Login accepts a well-formed email and password")]
    public void LOG_001()
    {
        var r = new LoginWithPasswordValidator().Validate(new LoginWithPasswordCommand("user@example.com", "S3cure-password!"));
        Obs.Write(output, Check(r));
        Assert.True(r.IsValid);
    }

    [Theory(DisplayName = "LOG-002 Login rejects an empty or malformed email")]
    [MemberData(nameof(BadEmailData))]
    public void LOG_002(string? email)
    {
        var r = new LoginWithPasswordValidator().Validate(new LoginWithPasswordCommand(email!, "S3cure-password!"));
        Obs.Write(output, $"email={(email is null ? "null" : $"\"{email}\"")} -> {Check(r)}");
        Assert.False(r.IsValid);
        Assert.Contains(r.Errors, e => e.PropertyName == "Email");
    }

    [Theory(DisplayName = "LOG-003 Login rejects an empty, blank or null password")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void LOG_003(string? password)
    {
        var r = new LoginWithPasswordValidator().Validate(new LoginWithPasswordCommand("user@example.com", password!));
        Obs.Write(output, $"password={(password is null ? "null" : $"\"{password}\"")} -> {Check(r)}");
        Assert.False(r.IsValid);
        Assert.Contains(r.Errors, e => e.PropertyName == "Password");
    }

    [Fact(DisplayName = "LOG-004 Login password length limit is 256 characters")]
    public void LOG_004()
    {
        var ok = new LoginWithPasswordValidator().Validate(new LoginWithPasswordCommand("user@example.com", new string('p', 256)));
        var tooLong = new LoginWithPasswordValidator().Validate(new LoginWithPasswordCommand("user@example.com", new string('p', 257)));
        Obs.Write(output, $"256 chars -> {Check(ok)}; 257 chars -> {Check(tooLong)}");
        Assert.True(ok.IsValid);
        Assert.False(tooLong.IsValid);
    }

    [Fact(DisplayName = "LOG-005 Login OTP verification requires a valid email, a code of at most 10 characters, a defined client type and a device id of at most 100")]
    public void LOG_005()
    {
        var v = new VerifyLoginOtpValidator();
        var good = new VerifyLoginOtpCommand("user@example.com", "1234", ClientType.Web, null);
        Assert.True(v.Validate(good).IsValid);
        var cases = new Dictionary<string, VerifyLoginOtpCommand>
        {
            ["empty code"] = good with { Code = "" },
            ["blank code"] = good with { Code = "   " },
            ["11-character code"] = good with { Code = new string('1', 11) },
            ["bad email"] = good with { Email = "nope" },
            ["undefined client type"] = good with { ClientType = (ClientType)99 },
            ["101-character device id"] = good with { DeviceId = new string('d', 101) }
        };
        foreach (var (name, cmd) in cases)
        {
            var r = v.Validate(cmd);
            Obs.Write(output, $"{name} -> {Check(r)}");
            Assert.False(r.IsValid, name);
        }
    }

    // ------------------------------------------------------------------------------------------------ registration
    [Fact(DisplayName = "REG-001 Registration form with valid data passes validation")]
    public void REG_001()
    {
        var r = new RequestRegistrationValidator().Validate(Form());
        Obs.Write(output, Check(r));
        Assert.True(r.IsValid);
    }

    [Theory(DisplayName = "REG-002 Registration rejects a missing, blank or over-long first or last name")]
    [InlineData(null, "Alharbi", "FirstName")]
    [InlineData("", "Alharbi", "FirstName")]
    [InlineData("   ", "Alharbi", "FirstName")]
    [InlineData("Sara", null, "LastName")]
    [InlineData("Sara", "", "LastName")]
    [InlineData("Sara", "   ", "LastName")]
    public void REG_002(string? first, string? last, string expectedField)
    {
        var r = new RequestRegistrationValidator().Validate(Form(first: first!, last: last!));
        Obs.Write(output, $"first={first ?? "null"} last={last ?? "null"} -> {Check(r)}");
        Assert.Contains(r.Errors, e => e.PropertyName == expectedField);
    }

    [Fact(DisplayName = "REG-003 Registration name length limit is 250 characters")]
    public void REG_003()
    {
        var ok = new RequestRegistrationValidator().Validate(Form(first: new string('a', 250), last: new string('b', 250)));
        var bad = new RequestRegistrationValidator().Validate(Form(first: new string('a', 251), last: new string('b', 251)));
        Obs.Write(output, $"250 -> {Check(ok)}; 251 -> {Check(bad)}");
        Assert.True(ok.IsValid);
        Assert.Contains(bad.Errors, e => e.PropertyName == "FirstName");
        Assert.Contains(bad.Errors, e => e.PropertyName == "LastName");
    }

    [Theory(DisplayName = "REG-004 Registration rejects an invalid email format")]
    [MemberData(nameof(BadEmailData))]
    public void REG_004(string? email)
    {
        var r = new RequestRegistrationValidator().Validate(Form(email: email!));
        Obs.Write(output, $"email={(email is null ? "null" : $"\"{email}\"")} -> {Check(r)}");
        Assert.Contains(r.Errors, e => e.PropertyName == "Email");
    }

    [Theory(DisplayName = "REG-005 Registration mobile number must be 4 to 15 digits")]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("123", false)]
    [InlineData("12a45678", false)]
    [InlineData("+96651234567", false)]
    [InlineData("5123 45678", false)]
    [InlineData("1234567890123456", false)]
    [InlineData("1234", true)]
    [InlineData("123456789012345", true)]
    public void REG_005(string? mobile, bool valid)
    {
        var r = new RequestRegistrationValidator().Validate(Form(mobile: mobile!));
        Obs.Write(output, $"mobile={(mobile is null ? "null" : $"\"{mobile}\"")} -> {Check(r)}");
        Assert.Equal(valid, !r.Errors.Any(e => e.PropertyName == "MobileNationalNumber"));
    }

    [Theory(DisplayName = "REG-006 Registration requires a positive mobile country id")]
    [InlineData((short)0)]
    [InlineData((short)-1)]
    public void REG_006(short country)
    {
        var r = new RequestRegistrationValidator().Validate(Form(country: country));
        Obs.Write(output, $"country={country} -> {Check(r)}");
        Assert.Contains(r.Errors, e => e.PropertyName == "MobileCountryId");
    }

    [Fact(DisplayName = "REG-007 Registration requires a date of birth")]
    public void REG_007()
    {
        var r = new RequestRegistrationValidator().Validate(Form(dob: default(DateOnly)) with { DateOfBirth = default });
        Obs.Write(output, Check(r));
        Assert.Contains(r.Errors, e => e.PropertyName == "DateOfBirth");
    }

    [Theory(DisplayName = "REG-008 Registration language must be ar or en")]
    [InlineData("fr", false)]
    [InlineData("", false)]
    [InlineData("english", false)]
    [InlineData("ar", true)]
    [InlineData("en", true)]
    public void REG_008(string language, bool valid)
    {
        var r = new RequestRegistrationValidator().Validate(Form(language: language));
        Obs.Write(output, $"language=\"{language}\" -> {Check(r)}");
        Assert.Equal(valid, !r.Errors.Any(e => e.PropertyName == "Language"));
    }

    [Fact(DisplayName = "REG-009 Registration requires the terms to be accepted")]
    public void REG_009()
    {
        var r = new RequestRegistrationValidator().Validate(Form(terms: false));
        Obs.Write(output, Check(r));
        Assert.Contains(r.Errors, e => e.PropertyName == "AcceptedTerms");
    }

    [Fact(DisplayName = "REG-010 Registration gender is optional but must be a defined value")]
    public void REG_010()
    {
        var none = new RequestRegistrationValidator().Validate(Form(gender: null));
        var bad = new RequestRegistrationValidator().Validate(Form(gender: (Gender)99));
        Obs.Write(output, $"null -> {Check(none)}; 99 -> {Check(bad)}");
        Assert.True(none.IsValid);
        Assert.Contains(bad.Errors, e => e.PropertyName == "Gender");
    }

    [Fact(DisplayName = "REG-011 Registration form has no password, password confirmation or user type field")]
    public void REG_011()
    {
        var fields = typeof(RequestRegistrationCommand).GetProperties().Select(p => p.Name).ToList();
        Obs.Write(output, "form fields: " + string.Join(", ", fields));
        Assert.DoesNotContain(fields, f => f.Contains("Password", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(fields, f => f.Contains("UserType", StringComparison.OrdinalIgnoreCase));
    }

    [Fact(DisplayName = "REG-012 Registration OTP verification requires a valid email and a code of at most 10 characters")]
    public void REG_012()
    {
        var v = new VerifyRegistrationValidator();
        Assert.True(v.Validate(new VerifyRegistrationCommand("user@example.com", "1234")).IsValid);
        foreach (var (name, cmd) in new Dictionary<string, VerifyRegistrationCommand>
        {
            ["empty code"] = new("user@example.com", ""),
            ["blank code"] = new("user@example.com", "   "),
            ["11-character code"] = new("user@example.com", new string('1', 11)),
            ["bad email"] = new("nope", "1234"),
            ["null email"] = new(null!, "1234")
        })
        {
            var r = v.Validate(cmd);
            Obs.Write(output, $"{name} -> {Check(r)}");
            Assert.False(r.IsValid, name);
        }
    }

    // ------------------------------------------------------------------------------------------------ otp resend
    [Theory(DisplayName = "OTP-001 Resend is accepted only for Registration, Login and PasswordReset")]
    [InlineData(OtpPurpose.Registration, true)]
    [InlineData(OtpPurpose.Login, true)]
    [InlineData(OtpPurpose.PasswordReset, true)]
    [InlineData(OtpPurpose.DependentCreation, false)]
    [InlineData(OtpPurpose.EmailChange, false)]
    public void OTP_001(OtpPurpose purpose, bool valid)
    {
        var r = new ResendOtpValidator().Validate(new ResendOtpCommand(purpose, "user@example.com"));
        Obs.Write(output, $"purpose={purpose} -> {Check(r)}");
        Assert.Equal(valid, r.IsValid);
    }

    [Fact(DisplayName = "OTP-002 Resend rejects an undefined purpose and a malformed email")]
    public void OTP_002()
    {
        var v = new ResendOtpValidator();
        var undefined = v.Validate(new ResendOtpCommand((OtpPurpose)99, "user@example.com"));
        var badEmail = v.Validate(new ResendOtpCommand(OtpPurpose.Login, "nope"));
        Obs.Write(output, $"purpose 99 -> {Check(undefined)}; bad email -> {Check(badEmail)}");
        Assert.False(undefined.IsValid);
        Assert.False(badEmail.IsValid);
    }

    public static IEnumerable<object?[]> BadEmailData() => BadEmails.Select(e => new object?[] { e });
}
