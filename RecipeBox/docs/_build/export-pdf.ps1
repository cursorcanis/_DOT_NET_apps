# Opens the generated .docx in Microsoft Word, refreshes the table of contents and page numbers,
# saves the .docx, and exports the .pdf next to it. Requires Word (Windows).
$ErrorActionPreference = 'Stop'
$docs = Resolve-Path (Join-Path $PSScriptRoot '..')
$docx = Join-Path $docs 'RecipeBox-Code-Walkthrough.docx'
$pdf  = Join-Path $docs 'RecipeBox-Code-Walkthrough.pdf'

$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.DisplayAlerts = 0
try {
    $doc = $word.Documents.Open($docx, $false, $false)
    # Note: Repaginate()/ComputeStatistics() crash Word's COM server on this document
    # (RPC_E_DISCONNECTED), so only the calls known to work are used.
    foreach ($toc in $doc.TablesOfContents) { $toc.Update() }
    $doc.Save()
    $doc.ExportAsFixedFormat($pdf, 17)   # 17 = wdExportFormatPDF
    try { $doc.Close($false) } catch { }
    Write-Output "OK"
    Write-Output "    $docx"
    Write-Output "    $pdf"
}
finally {
    try { $word.Quit() } catch { }
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($word) | Out-Null
}
