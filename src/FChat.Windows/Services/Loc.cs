namespace FChat.Windows.Services;

/// <summary>English and Persian text for the login screen.</summary>
public sealed class Loc
{
    public string Tagline { get; init; } = "";
    public string WelcomeBack { get; init; } = "";
    public string SignInSub { get; init; } = "";
    public string EmailLabel { get; init; } = "";
    public string PasswordLabel { get; init; } = "";
    public string NeedPassword { get; init; } = "";
    public string WrongPassword { get; init; } = "";
    public string InvalidEmail { get; init; } = "";
    public string WrongCode { get; init; } = "";
    public string SixDigits { get; init; } = "";
    public string RateLimited { get; init; } = "";
    public string WaitSeconds { get; init; } = "";
    public string TooManyCodes { get; init; } = "";
    public string EmailFailed { get; init; } = "";
    public string TooManyAttempts { get; init; } = "";
    public string CodeExpired { get; init; } = "";
    public string NetworkError { get; init; } = "";
    public string KeyError { get; init; } = "";
    public string GenericError { get; init; } = "";
    public string ContinueLabel { get; init; } = "";
    public string SafeNote { get; init; } = "";
    public string CodeTitle { get; init; } = "";
    public string CodeSentEmail { get; init; } = "";
    public string CodeSentSession { get; init; } = "";
    public string CodeLabel { get; init; } = "";
    public string VerifyBtn { get; init; } = "";
    public string Resend { get; init; } = "";
    public string ResendIn { get; init; } = "";
    public string SendEmail { get; init; } = "";
    public string ChangeEmail { get; init; } = "";
    public string NameTitle { get; init; } = "";
    public string NameSub { get; init; } = "";
    public string NameLabel { get; init; } = "";
    public string NameTooShort { get; init; } = "";
    public string DoneTitle { get; init; } = "";
    public string SignedInAs { get; init; } = "";
    public string Logout { get; init; } = "";
    public string NextNote { get; init; } = "";
    public string Checking { get; init; } = "";
    public string Back { get; init; } = "";

    private static readonly Loc English = new()
    {
        Tagline = "Chat • Share • Discover",
        WelcomeBack = "Welcome Back!",
        SignInSub = "Sign in or create your account to continue to FChat",
        EmailLabel = "Email address",
        PasswordLabel = "Account password",
        NeedPassword = "This account has a password. Enter it to get the code by email.",
        WrongPassword = "The password is not correct.",
        InvalidEmail = "Enter a valid email address.",
        WrongCode = "The code is not correct.",
        SixDigits = "Enter the full 6-digit code.",
        RateLimited = "Too many tries. Wait a minute and try again.",
        WaitSeconds = "Wait {0} seconds before you request a new code.",
        TooManyCodes = "Too many codes requested. Try again later.",
        EmailFailed = "We could not send the code email. Try again.",
        TooManyAttempts = "Too many wrong tries. Request a new code.",
        CodeExpired = "This code is invalid or expired. Request a new one.",
        NetworkError = "No connection. Check your internet.",
        KeyError = "This build is missing the app key.",
        GenericError = "Something went wrong. Try again.",
        ContinueLabel = "Continue",
        SafeNote = "Your data is safe with FChat",
        CodeTitle = "Check your inbox",
        CodeSentEmail = "We sent a 6-digit code to {0}.",
        CodeSentSession = "We sent a 6-digit code to your active FChat device.",
        CodeLabel = "6-digit code",
        VerifyBtn = "Verify",
        Resend = "Resend code",
        ResendIn = "Resend in {0}s",
        SendEmail = "Send code to email",
        ChangeEmail = "Use another email",
        NameTitle = "What should we call you?",
        NameSub = "This name shows on your profile.",
        NameLabel = "Display name",
        NameTooShort = "Enter at least 2 characters.",
        DoneTitle = "You're in!",
        SignedInAs = "Signed in as {0}",
        Logout = "Sign out",
        NextNote = "Chat screens come next.",
        Checking = "Checking your account…",
        Back = "Back",
    };

    private static readonly Loc Persian = new()
    {
        Tagline = "چت • اشتراک • کشف",
        WelcomeBack = "خوش برگشتی!",
        SignInSub = "وارد شو یا حسابت را بساز تا ادامه دهی",
        EmailLabel = "آدرس ایمیل",
        PasswordLabel = "رمز حساب",
        NeedPassword = "این حساب رمز دارد. برای دریافت کد در ایمیل، رمز را وارد کن.",
        WrongPassword = "رمز درست نیست.",
        InvalidEmail = "یک ایمیل درست وارد کن.",
        WrongCode = "کد درست نیست.",
        SixDigits = "کد ۶ رقمی را کامل وارد کن.",
        RateLimited = "تلاش زیاد بود. یک دقیقه صبر کن.",
        WaitSeconds = "تا {0} ثانیه صبر کن و دوباره کد بگیر.",
        TooManyCodes = "کدهای زیادی درخواست شد. بعداً دوباره تلاش کن.",
        EmailFailed = "فرستادن ایمیل کد ممکن نشد. دوباره تلاش کن.",
        TooManyAttempts = "تلاش اشتباه زیاد بود. کد جدید بگیر.",
        CodeExpired = "این کد نامعتبر یا منقضی است. کد جدید بگیر.",
        NetworkError = "اتصال برقرار نیست. اینترنتت را بررسی کن.",
        KeyError = "این نسخه کلید برنامه را ندارد.",
        GenericError = "مشکلی پیش آمد. دوباره تلاش کن.",
        ContinueLabel = "ادامه",
        SafeNote = "اطلاعاتت در FChat امن است",
        CodeTitle = "ایمیلت را ببین",
        CodeSentEmail = "کد ۶ رقمی را به {0} فرستادیم.",
        CodeSentSession = "کد ۶ رقمی را به دستگاه فعال FChat فرستادیم.",
        CodeLabel = "کد ۶ رقمی",
        VerifyBtn = "تایید",
        Resend = "ارسال دوباره کد",
        ResendIn = "ارسال دوباره تا {0} ثانیه",
        SendEmail = "ارسال کد به ایمیل",
        ChangeEmail = "استفاده از ایمیل دیگر",
        NameTitle = "چه اسمی برایت بگذاریم؟",
        NameSub = "این اسم در پروفایل تو نمایش داده می‌شود.",
        NameLabel = "نام نمایشی",
        NameTooShort = "نام باید حداقل ۲ حرف باشد.",
        DoneTitle = "وارد شدی!",
        SignedInAs = "وارد شده با {0}",
        Logout = "خروج",
        NextNote = "صفحه‌های چت در مرحله بعد اضافه می‌شوند.",
        Checking = "در حال بررسی حساب…",
        Back = "بازگشت",
    };

    public static Loc For(string lang) => lang == "fa" ? Persian : English;
}
