#requires -Version 7.4
using namespace Microsoft.CodeAnalysis
using namespace Microsoft.CodeAnalysis.CSharp
using namespace System.IO
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'ApexMovement requires Windows and .NET Framework.' }
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
$root = $PSScriptRoot
$obj = Join-Path $root 'artifacts/obj'
$out = Join-Path $root 'artifacts/single'
foreach ($dir in $obj, $out) { [void][Directory]::CreateDirectory($dir) }
$compiler = Join-Path $obj 'CompileResources.exe'
& "$fx/csc.exe" /nologo /r:System.Windows.Forms.dll "/out:$compiler" "$root\tools\CompileResources.cs"
if ($LASTEXITCODE) { throw 'Cannot build the .resx compiler.' }

function Build-ApexAssembly([string]$project) {
    $dir = Join-Path $root $project
    [xml]$xml = [File]::ReadAllText("$dir/$project.csproj")
    $properties = $xml.Project.PropertyGroup[0]
    $assembly = $properties.AssemblyName
    $main = $properties.OutputType -eq 'WinExe'
    $trees = [Collections.Generic.List[SyntaxTree]]::new()
    foreach ($item in $xml.SelectNodes("//*[local-name()='Compile']")) {
        $file = [Path]::GetFullPath((Join-Path $dir $item.Include))
        $source = [File]::ReadAllText($file)
        $name = [Path]::GetRelativePath($root, $file)
        $trees.Add([CSharpSyntaxTree]::ParseText($source, $null, $name))
    }
    $refs = [Collections.Generic.List[MetadataReference]]::new()
    $refs.Add([MetadataReference]::CreateFromFile("$fx/mscorlib.dll"))
    foreach ($item in $xml.SelectNodes("//*[local-name()='Reference']")) {
        $refs.Add([MetadataReference]::CreateFromFile("$fx/$($item.Include).dll"))
    }
    $resources = [Collections.Generic.List[ResourceDescription]]::new()
    $pairs = @()
    foreach ($item in $xml.SelectNodes("//*[local-name()='EmbeddedResource']")) {
        if ($item.Include.Contains('*')) {
            # Resolve the two asset trees in a stable order, including nested layouts.
            $folder = $item.Include.Split('\')[1]
            if ($folder -notin 'keyboards','LICENSES') { throw 'Unexpected bundle folder.' }
            $assets = Join-Path $root $folder
            $pattern = [Path]::GetFileName($item.Include)
            $files = [string[]][Directory]::GetFiles($assets,$pattern,[SearchOption]::AllDirectories)
            [Array]::Sort($files,[StringComparer]::Ordinal)
            foreach ($asset in $files) {
                $relative = [Path]::GetRelativePath($root,$asset)
                $open = { return [IO.File]::OpenRead($asset) }.GetNewClosure()
                $resources.Add([ResourceDescription]::new("Bundle\$relative",[Func[Stream]]$open,$true))
            }
            continue
        }
        $file = Join-Path $dir $item.Include
        $logical = $item.LogicalName
        if ($file.EndsWith('.resx')) {
            $logical = $properties.RootNamespace + '.' + [Path]::ChangeExtension($item.Include,'resources').Replace('\','.')
            $pairs += $file
            $file = Join-Path $obj $logical
            $pairs += $file
        }
        if (!$logical) { throw "Missing resource name for $file" }
        $open = { return [IO.File]::OpenRead($file) }.GetNewClosure()
        $resources.Add([ResourceDescription]::new($logical,[Func[Stream]]$open,$true))
    }
    if ($pairs.Count) {
        & $compiler @pairs
        if ($LASTEXITCODE) { throw 'WinForms resource compilation failed.' }
    }
    $kind = if ($main) { [OutputKind]::WindowsApplication } else { [OutputKind]::DynamicallyLinkedLibrary }
    $options = [CSharpCompilationOptions]::new($kind).WithOptimizationLevel([OptimizationLevel]::Release).WithDeterministic($true)
    if ($main) { $options = $options.WithPlatform([Platform]::AnyCpu32BitPreferred) }
    $compilation = [CSharpCompilation]::Create($assembly,$trees,$refs,$options)
    $extension = if ($main) { '.exe' } else { '.dll' }
    $target = Join-Path $out ($assembly + $extension)
    $icon = $native = $stream = $null
    try {
        if ($main) { $icon = [File]::OpenRead((Join-Path $dir $xml.SelectSingleNode("//*[local-name()='ApplicationIcon']").InnerText)) }
        $native = $compilation.CreateDefaultWin32Resources($true,(!$main),$null,$icon)
        $stream = [File]::Create("$obj/$assembly$extension")
        $result = $compilation.Emit($stream,$null,$null,$native,$resources)
    } finally {
        if ($stream) { $stream.Dispose() }
        if ($native) { $native.Dispose() }
        if ($icon) { $icon.Dispose() }
    }
    $result.Diagnostics | Where-Object Severity -in Warning,Error | ForEach-Object ToString
    if (!$result.Success) { throw "Failed to compile $project" }
    [File]::Copy("$obj/$assembly$extension",$target,$true)
    Write-Host "Built $target ($($resources.Count) resources)"
}

Build-ApexAssembly 'NohBoard'
