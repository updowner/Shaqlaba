using System;
using System.Runtime.InteropServices;

namespace KeyboardMess
{
    // Only the leading methods of each Windows spell-check interface are needed.
    internal static class Spelling
    {
        [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFactory
        {
            void SupportedLanguages(out IntPtr list);
            void IsSupported([MarshalAs(UnmanagedType.LPWStr)] string tag, out int supported);
            void CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string tag, out IChecker checker);
        }

        [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IChecker
        {
            void LanguageTag(out IntPtr language);
            void Check([MarshalAs(UnmanagedType.LPWStr)] string word, out IErrors errors);
        }

        [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IErrors
        {
            [PreserveSig] int Next(out IntPtr error);
        }

        private static IChecker Create(params string[] tags)
        {
            try
            {
                var factory = (IFactory)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")));
                foreach (string tag in tags)
                {
                    int supported;
                    factory.IsSupported(tag, out supported);
                    if (supported == 0) continue;
                    IChecker checker;
                    factory.CreateSpellChecker(tag, out checker);
                    if (checker != null) return checker;
                }
            }
            catch (COMException) { }
            catch (InvalidCastException) { }
            return null;
        }

        private static readonly Lazy<IChecker> English = new Lazy<IChecker>(() => Create("en-US", "en-GB"));
        private static readonly Lazy<IChecker> Arabic = new Lazy<IChecker>(() => Create("ar-SA", "ar-AE", "ar"));

        internal static bool Known(string word, bool arabic)
        {
            if (word.Length < 3 || word.Length > 48) return false;
            IChecker checker = (arabic ? Arabic : English).Value;
            if (checker == null) return false;
            IErrors errors = null;
            try
            {
                checker.Check(word, out errors);
                if (errors == null) return false;
                IntPtr error;
                int hr = errors.Next(out error);
                if (error != IntPtr.Zero) Marshal.Release(error);
                return hr == 1;
            }
            catch (COMException) { return false; }
            finally { if (errors != null) Marshal.ReleaseComObject(errors); }
        }
    }
}
