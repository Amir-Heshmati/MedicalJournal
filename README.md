# نشریه پزشکی

وب‌سایت فارسی خبرگزاری پزشکی و نشریه با ASP.NET Core MVC روی .NET 10، Razor Views، Bootstrap RTL و SQL Server.

## ساختار

- `Web` مسیرها، Controller، ViewModel، صفحات Razor و پنل تحریریه در Editorial Area.
- `Application` قراردادهای خواندن و گردش انتشار.
- `Domain` قواعد تغییر وضعیت مطلب و انتشار شماره.
- `Infrastructure` دسترسی به داده با EF Core، Identity Store و Migrationها.

## اجرای محلی

پیش‌نیازها شامل .NET 10 SDK و SQL Server محلی با دسترسی ایجاد دیتابیس است. اتصال پیش‌فرض به `localhost` و پایگاه `MedicalJournal` از احراز هویت ویندوز استفاده می‌کند. در صورت نیاز `ConnectionStrings__Journal` را در محیط اجرا تنظیم کنید.

در PowerShell از ریشه مخزن اجرا کنید. برای هر نقش نام کاربری و رمز قوی جداگانه وارد کنید. رمز در ورودی پنهان گرفته می‌شود و بعد از راه‌اندازی از محیط همین فرایند پاک می‌شود.

```powershell
dotnet tool restore
$env:Setup__Author__User = 'journal-author'
$env:Setup__Editor__User = 'journal-editor'
$env:Setup__Author__Password = Read-Host 'Author password' -MaskInput
$env:Setup__Editor__Password = Read-Host 'Editor password' -MaskInput

try {
    dotnet run --project src/MedicalJournal.Web -- --initialize
} finally {
    Remove-Item Env:Setup__Author__Password, Env:Setup__Editor__Password
}

dotnet run --project src/MedicalJournal.Web
```

مرورگر را روی `http://localhost:5045` باز کنید و به «ورود تیم نشریه» بروید. سردبیر شماره را باز می‌کند. نویسنده خبر یا مطلب شماره را ثبت و برای بازبینی ارسال می‌کند. سردبیر آن را تایید می‌کند. خبر مستقل منتشر می‌شود و مطالب تاییدشده با انتشار شماره در آرشیو عمومی ظاهر می‌شوند.

## اجرای محلی

وب‌سرور فقط روی loopback گوش می‌دهد. برای تغییر پورت، متغیر `LocalPort` را تنظیم کنید. همه استایل‌ها و اسکریپت‌های مصرفی از فایل‌های همین پروژه بارگذاری می‌شوند. در زمان اجرا به سرویس اینترنتی نیازی نیست. اولین بازیابی بسته‌های NuGet در صورت خالی بودن کش به دسترسی به منبع بسته‌ها نیاز دارد.

### اصلاح مطلب و فایل‌های شماره

سردبیر می‌تواند هنگام بازبینی، مطلب را با توضیح برای اصلاح برگرداند. نویسنده همان پیش‌نویس را ویرایش و دوباره ارسال می‌کند. در بخش شماره‌های باز، سردبیر می‌تواند جلد JPEG و فایل PDF بدهد. فایل‌ها در SQL Server ذخیره می‌شوند و با انتشار شماره، از صفحه همان شماره در دسترس قرار می‌گیرند.
