using Klyroo.Spreadsheet;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class Catalog
{
    /// <summary>Components of the Klyroo.Spreadsheet package: the Package of their bundle entry is Klyroo.Spreadsheet.</summary>
    private static readonly ComponentDoc[] SpreadsheetLib =
    [
        new("spreadsheet-import", "SpreadsheetImport", "Import", "A wizard that imports a CSV, TSV, text, .xlsx or .xls file, or pasted rows, in five steps: file, columns, values, review and import (KlySpreadsheetImport). It renders a SpreadsheetImporter that you create from a typed schema, and it never touches your row class: it reads and edits cells as text. The importer holds the state, and OnSubmit of the schema receives the importable rows as typed values.",
            [new("A schema and a loaded file", typeof(Examples.SpreadsheetImportExample), "SpreadsheetSchema.For builds the schema from the properties of the row class: the kind of each column follows the property type, and an enum column offers one option per value unless Options gives labels and aliases such as the euro sign. A property that cannot hold an empty cell, such as the decimal or the enum here, makes its column required. The file is loaded from code with LoadText, which detects the separator and the header row, and the component shows it because it subscribes to the Changed event of the importer. The second row has a negative price, so the Min rule blocks it. The wizard needs an interactive render mode to move between steps."),
             new("Banner, renamed headers and rules", typeof(Examples.SpreadsheetBannerExample), "The importer scans the first rows of the file and picks the one that matches the most columns, so the title above the header is ignored and HeaderRowNumber says where the header was found. Headers lists alternative spellings of a column, DecimalSeparator reads 49,90, and Pattern and Min add rules with a message. A blocked row does not reach OnSubmit, which receives the importable rows, each one with the typed row in Value. PageSize changes the rows of the review table per page. Keep the importer in a field of the page, one per user and per import."),
             new("Pasted rows without the wizard", typeof(Examples.SpreadsheetPasteExample), "Paste is LoadText with the default name clipboard.tsv, and cells copied from Excel or Google Sheets arrive separated by tabs, which the separator detection recognizes. With Wizard false the component renders only the current step, with no step bar and no buttons, so your page decides when to move on, with NextStep, PreviousStep and SubmitAsync on the importer. Loading needs an interactive render mode.")],
            [typeof(KlySpreadsheetImport)]),
    ];
}
