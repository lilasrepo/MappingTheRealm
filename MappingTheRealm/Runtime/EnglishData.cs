using System;
using Lumina;
using Lumina.Data;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace MappingTheRealm.Navigation;

// porting-note: the TC client ships no English sheets, so this reads the client language.
internal static class EnglishData
{
    internal static Language LanguageFor(GameData data) =>
        data.Options.DefaultExcelLanguage;

    internal static ExcelSheet<T>? Sheet<T>() where T : struct, IExcelRow<T> =>
        Svc.Data.GetExcelSheet<T>();

    internal static T? Row<T>(uint id) where T : struct, IExcelRow<T> =>
        Sheet<T>()?.GetRowOrDefault(id);
}
