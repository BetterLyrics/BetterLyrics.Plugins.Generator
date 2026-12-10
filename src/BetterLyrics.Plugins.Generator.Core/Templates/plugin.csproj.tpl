<Project Sdk="Microsoft.NET.Sdk">

	<PropertyGroup>
		<TargetFramework>net10.0</TargetFramework>
		<ImplicitUsings>enable</ImplicitUsings>
		<Nullable>enable</Nullable>
		<EnableDynamicLoading>true</EnableDynamicLoading>
		<Version>{{Version}}</Version>
		<Authors>{{AuthorsXml}}</Authors>
		<Company>$(Authors)</Company>
		<Copyright>Copyright © {{Year}} $(Authors)</Copyright>
		<Description>{{DescriptionXml}}</Description>{{RepositoryUrlXml}}
	</PropertyGroup>

	<PropertyGroup>
		<!-- Host assemblies used to trim shared dependencies while packing. Run eng/get-host.ps1 once,
		     or keep a BetterLyrics checkout next to this repository. -->
		<BetterLyricsHostDir Condition="'$(BetterLyricsHostDir)' == '' and Exists('$(MSBuildProjectDirectory)\..\..\BetterLyrics')">$(MSBuildProjectDirectory)\..\..\BetterLyrics</BetterLyricsHostDir>
		<BetterLyricsHostDir Condition="'$(BetterLyricsHostDir)' == ''">$(MSBuildProjectDirectory)\..\.host</BetterLyricsHostDir>
	</PropertyGroup>

	<ItemGroup>
		<None Update="Langs\*.json">
			<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
		</None>
	</ItemGroup>

	<ItemGroup>
		<PackageReference Include="BetterLyrics.DevTools" Version="{{DevToolsVersion}}" />
		<PackageReference Include="BetterLyrics.Sdk" Version="{{SdkVersion}}" />
	</ItemGroup>

</Project>
