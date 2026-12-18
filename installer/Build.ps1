$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $wix = '.work\wix\wix.exe'
    if (!(Test-Path $wix)) {
        dotnet tool install wix --version 5.0.2 --tool-path .work/wix
        if ($LASTEXITCODE) { throw 'WiX install failed' }
    }
    $project = 'ChingchongLearn\ChingchongLearn.csproj'
    $version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version
    $stage = ".work\publish-$version"
    dotnet publish $project -o $stage -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None
    if ($LASTEXITCODE) { throw 'Publish failed' }

    # Keep the installation separate from the SQLite profile in LocalAppData\HanziQuest.
    function New-FileElements($subdir, $prefix) {
        $index = 0
        foreach ($file in (Get-ChildItem -LiteralPath (Join-Path $stage $subdir) -File | Sort-Object Name)) {
            $index++
            $source = [Security.SecurityElement]::Escape($file.FullName)
            "<File Id='$prefix$index' Source='$source' />"
        }
    }
    $xml = @"
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">
 <Package Name="Hanzi Quest" Manufacturer="Hanzi Quest" Version="$version" Scope="perUser" Language="1033" Codepage="65001" UpgradeCode="6847BF21-AD48-4A12-B02C-5FFE0724619D">
  <MajorUpgrade DowngradeErrorMessage="A newer version of Hanzi Quest is already installed." />
  <MediaTemplate EmbedCab="yes" CompressionLevel="low" />
  <StandardDirectory Id="ProgramMenuFolder" />
  <StandardDirectory Id="DesktopFolder" />
  <StandardDirectory Id="LocalAppDataFolder">
   <Directory Id="INSTALLFOLDER" Name="HanziQuestApp">
    <Component Id="Main" Guid="6C41C726-1383-4964-8CB8-A06E8E7A2827">
     <RegistryValue Root="HKCU" Key="Software\HanziQuest\Install" Name="Version" Type="string" Value="[ProductVersion]" KeyPath="yes"/>
     <File Id="HanziExe" Source="$stage\HanziQuest.exe"/>
     <Shortcut Id="StartShortcut" Directory="ProgramMenuFolder" Name="Hanzi Quest" Target="[#HanziExe]" WorkingDirectory="INSTALLFOLDER"/>
     <Shortcut Id="DesktopShortcut" Directory="DesktopFolder" Name="Hanzi Quest" Target="[#HanziExe]" WorkingDirectory="INSTALLFOLDER"/>
     <RemoveFolder Id="CleanInstallFolder" On="uninstall"/>
    </Component>
    <Directory Id="Assets" Name="Assets">
     <Directory Id="Audio" Name="Audio">
      <Component Id="SoundFiles" Guid="EED0BBF0-0CCC-40A8-83C1-D29762B78061">
       <RegistryValue Root="HKCU" Key="Software\HanziQuest\Install" Name="Audio" Type="integer" Value="1" KeyPath="yes"/>
       $(New-FileElements 'Assets\Audio' 'Clip')
       <RemoveFolder Id="CleanAudio" On="uninstall"/>
       <RemoveFolder Id="CleanAssets" Directory="Assets" On="uninstall"/>
      </Component>
     </Directory>
    </Directory>
    <Directory Id="Data" Name="Data">
     <Component Id="Content" Guid="D61F226C-7889-4B40-ACE5-B09336C5AF82">
      <RegistryValue Root="HKCU" Key="Software\HanziQuest\Install" Name="Data" Type="integer" Value="1" KeyPath="yes"/>
      $(New-FileElements 'Data' 'Course')
      <RemoveFolder Id="CleanData" On="uninstall"/>
     </Component>
     <Directory Id="Strokes" Name="Strokes">
      <Component Id="Writing" Guid="E7047C61-A470-4F82-A57C-C1F0B72CAE71">
       <RegistryValue Root="HKCU" Key="Software\HanziQuest\Install" Name="Writing" Type="integer" Value="1" KeyPath="yes"/>
       $(New-FileElements 'Data\Strokes' 'Char')
       <RemoveFolder Id="CleanStrokes" On="uninstall"/>
      </Component>
     </Directory>
    </Directory>
   </Directory>
  </StandardDirectory>
  <Feature Id="Study" Title="Hanzi Quest" Level="1">
   <ComponentRef Id="Main"/><ComponentRef Id="SoundFiles"/><ComponentRef Id="Content"/><ComponentRef Id="Writing"/>
  </Feature>
 </Package>
</Wix>
"@
    $xml | Set-Content -LiteralPath .work\Setup.wxs -Encoding utf8
    & $wix build .work\Setup.wxs -arch x64 -pdbtype none -o "HanziQuest-$version-win-x64.msi"
    if ($LASTEXITCODE) { throw 'MSI build failed' }
} finally { Pop-Location }
