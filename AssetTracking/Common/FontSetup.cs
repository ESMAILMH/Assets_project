using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AssetTracking.Common;

/// <summary>
/// خط البرنامج Cairo غير موجود في Windows افتراضياً، لذلك يأتي مع البرنامج في مجلد Fonts
/// ويُثبَّت تلقائياً للمستخدم الحالي عند أول تشغيل (لا يحتاج صلاحيات مدير).
/// </summary>
public static class FontSetup
{
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern int AddFontResource(string fileName);

    public static bool IsInstalled()
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name.Equals(Theme.FontName, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>يثبّت الخط إن لم يكن مثبتاً. يرجع true إذا تم التثبيت الآن (يلزم إعادة تشغيل البرنامج ليظهر).</summary>
    public static bool EnsureInstalled()
    {
        if (IsInstalled()) return false;
        string source = Path.Combine(AppContext.BaseDirectory, "Fonts");
        if (!Directory.Exists(source)) return false;

        try
        {
            // مجلد خطوط المستخدم (Windows 10 إصدار 1809 أو أحدث)
            string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Windows", "Fonts");
            Directory.CreateDirectory(target);
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Fonts");

            string[] files = Directory.GetFiles(source, "*.ttf");

            // ثُبّت الخط في مرة سابقة لكن Windows لا يراه (إصدار قديم من Windows 10 لا يدعم خطوط المستخدم،
            // أو يحتاج تسجيل خروج). لا نعيد التثبيت ولا نغلق البرنامج حتى لا يتكرر ذلك في كل تشغيل،
            // بل يعمل البرنامج بالخط الافتراضي، وننبّه المستخدم مرة واحدة فقط.
            if (files.All(f => File.Exists(Path.Combine(target, Path.GetFileName(f)))))
            {
                WarnOnce(source);
                return false;
            }

            foreach (string file in files)
            {
                string dest = Path.Combine(target, Path.GetFileName(file));
                if (!File.Exists(dest)) File.Copy(file, dest);
                key.SetValue(Path.GetFileNameWithoutExtension(file).Replace('-', ' ') + " (TrueType)", dest);
                AddFontResource(dest);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Ui.Warn("تعذر تثبيت خط Cairo تلقائياً. ثبّته يدوياً من مجلد Fonts بجانب البرنامج:\n" +
                    "زر الفأرة الأيمن على الملف ← تثبيت.\n\n" + ex.Message);
            return false;
        }
    }

    /// <summary>رسالة لمرة واحدة فقط: كيف يُثبَّت الخط يدوياً إن لم يتعرف عليه Windows.</summary>
    private static void WarnOnce(string source)
    {
        string marker = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AssetTracking", "font-warning-shown");
        if (File.Exists(marker)) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(marker)!);
            File.WriteAllText(marker, DateTime.Now.ToString("s"));
        }
        catch (Exception) { /* لا يهم إن لم يُحفظ */ }

        Ui.Warn("لم يتعرف Windows على خط Cairo، وسيعمل البرنامج بالخط الافتراضي.\n\n" +
                "لتثبيت الخط يدوياً: افتح المجلد التالي، ثم اضغط بالزر الأيمن على كل ملف خط ← «تثبيت لجميع المستخدمين»:\n" +
                source + "\n\nأو سجّل الخروج من Windows ثم ادخل من جديد.");
    }
}
