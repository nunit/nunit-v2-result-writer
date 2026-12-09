#tool nuget:?package=NUnit.ConsoleRunner&version=4.0.0-beta.5

// Load the recipe
#load nuget:?package=NUnit.Cake.Recipe&version=2.0.0-beta.6
// Comment out above line and uncomment below for local tests of recipe changes
//#load ../NUnit.Cake.Recipe/recipe/*.cake

static readonly ExtensionSpecifier[] AGENTS = [
    new("NUnit.Extension.Net462PluggableAgent", "nunit-extension-net462-pluggable-agent", "4.1.2"),
    new("NUnit.Extension.Net80PluggableAgent", "nunit-extension-net80-pluggable-agent", "4.1.3"),
    new("NUnit.Extension.Net90PluggableAgent", "nunit-extension-net90-pluggable-agent", "4.1.2") ];

// The standard console runs every package test. The .NET console (NUnit4DotNetRunner)
// is left out until nunit/NUnit.Cake.Recipe#142 is fixed.
static readonly IPackageTestRunner StandardRunner =
    new NUnitConsoleRunner("NUnit.ConsoleRunner", "4.0.0-beta.5") { Dependencies = AGENTS };

// Initialize BuildSettings
BuildSettings.Initialize(
    Context,
    "NUnit V2 Result Writer",
    "nunit-v2-result-writer",
    solutionFile: "nunit-v2-result-writer.sln",
	unitTestRunner: new NUnitLiteRunner(),
	unitTests: "**/*.tests.exe");

const string NUNIT3_RESULT_FILE = "TestResult.xml";
const string NUNIT2_RESULT_FILE = "NUnit2TestResult.xml";

PackageTest[] PackageTests = new PackageTest[]
{
	new PackageTest(1, "SingleAssembly_Net462")
	{
		Description = "Run mock-assembly targeting .NET Framework 4.6.2",
		Arguments = $"net462/mock-assembly.dll --result={NUNIT3_RESULT_FILE} --result={NUNIT2_RESULT_FILE};format=nunit2",
		ExpectedResult = new ExpectedResult("Failed")
		{
		 	Assemblies = new[] { new ExpectedAssemblyResult("mock-assembly.dll", ".NETFramework,Version=v4.6.2") }
		},
		TestRunner = StandardRunner
	},

	new PackageTest(1, "SingleAssembly_Net60")
	{
		Description = "Run mock-assembly targeting .NET 6.0",
		Arguments = $"net6.0/mock-assembly.dll --result={NUNIT3_RESULT_FILE} --result={NUNIT2_RESULT_FILE};format=nunit2",
		ExpectedResult = new ExpectedResult("Failed")
		{
		 	Assemblies = new[] { new ExpectedAssemblyResult("mock-assembly.dll", ".NETCoreApp,Version=v6.0") }
		}                                                         
	},
	
	new PackageTest(1, "TwoAssemblies_Net462_plus_Net60")
	{
		Description = "Run two copies of mock-assembly targeting .NET 4.6.2 and .NET 6.0",
		Arguments = $"net462/mock-assembly.dll net6.0/mock-assembly.dll --result={NUNIT3_RESULT_FILE} --result={NUNIT2_RESULT_FILE};format=nunit2",
		ExpectedResult =new ExpectedResult("Failed") {
			Assemblies = new[] {
				new ExpectedAssemblyResult("mock-assembly.dll", ".NETFramework,Version=v4.6.2"),
				new ExpectedAssemblyResult("mock-assembly.dll", ".NETCoreApp,Version=v6.0")
			}
		},
		TestRunner = StandardRunner
	},

	// Not currently working... need to fix in version 3.9.0 of NUnitProjectLoader
	//new PackageTest(1, "NUnitProject")
	//{
	//	Description = "Run NUnit project with two assemblies",
	//	Arguments = $"../../TwoMockAssemblies.nunit --result={NUNIT3_RESULT_FILE} --result={NUNIT2_RESULT_FILE};format=nunit2",
	//	ExpectedResult = new ExpectedResult("Failed")
	//	{
	//		Assemblies = new[] {
	//			new ExpectedAssemblyResult("mock-assembly.dll", ".NETFramework,Version=v4.6.2"),
	//			new ExpectedAssemblyResult("mock-assembly.dll", ".NETCoreApp,Version=v6.0")
	//		}
	//	},
	//	ExtensionsNeeded = new[] { KnownExtensions.NUnitProjectLoader.SetVersion("3.8.0") }
	//}
};

//////////////////////////////////////////////////////////////////////
// NUGET PACKAGE
//////////////////////////////////////////////////////////////////////

BuildSettings.Packages.Add(
	new NuGetPackage(
		"NUnit.Extension.NUnitV2ResultWriter",
		source: "nuget/nunit-v2-result-writer.nuspec",
		checks: new PackageCheck[] {
			HasFiles("LICENSE.txt", "nunit_256.png"),
			HasDirectory("tools/net462").WithFile("nunit-v2-result-writer.dll"),
			HasDirectory("tools/net462").WithFile("nunit-v2-result-writer.dll"),
			HasDirectory("tools/net462").WithFile("nunit.engine.api.dll"),
			HasDirectory("tools/net6.0").WithFile("nunit-v2-result-writer.dll"),
			HasDirectory("tools/net6.0").WithFile("nunit.engine.api.dll") },
		tests: PackageTests,
		testRunners: [StandardRunner]
    ));

//////////////////////////////////////////////////////////////////////
// CHOCOLATEY PACKAGE
//////////////////////////////////////////////////////////////////////

BuildSettings.Packages.Add(
	new ChocolateyPackage(
		"nunit-extension-nunit-v2-result-writer",
		source: "choco/nunit-v2-result-writer.nuspec",
		checks: new PackageCheck[] {
			HasDirectory("tools").WithFiles("LICENSE.txt", "VERIFICATION.txt", "nunit_256.png", "nunit-v2-result-writer.legacy.addins"),
			HasDirectory("tools/net462").WithFile("nunit-v2-result-writer.dll"),
			HasDirectory("tools/net462").WithFile("nunit.engine.api.dll"),
			HasDirectory("tools/net6.0").WithFile("nunit-v2-result-writer.dll"),
			HasDirectory("tools/net6.0").WithFile("nunit.engine.api.dll") },
		tests: PackageTests,
		testRunners: [StandardRunner]
    ));

//////////////////////////////////////////////////////////////////////
// FINAL CHECK AFTER PACKAGE TESTS HAVE RUN
//////////////////////////////////////////////////////////////////////

// The recipe handles checking the standard nunit3 test result file but
// not the nunit2 format file we produce in the package tests. We handle
// that check in a TaskTeardown event. Currently, we only check that the
// file exists.

// TODO: Perform this check for each test as it is run rather than
// after the Package task completes. This requires changes to the
// recipe itself.

// TODO: Check the internal format of the files.

//TaskTeardown(teardownContext =>
//{
//	if (teardownContext.Task.Name == "Package")
//	{
//		Banner.Display("Check the NUnit2 format result files", '=', 78);

//		foreach(var package in BuildSettings.Packages)
//		{
//			Banner.Display( package.PackageFileName );

//			//Console.WriteLine( package.PackageResultDirectory);
//			int index = 0;
//			foreach (var dir in teardownContext.GetDirectories(package.PackageResultDirectory + "*"))
//			{
//				var nunit2ResultFile = dir.CombineWithFilePath("NUnit2TestResult.xml");
//				Console.WriteLine($"{++index}. {dir.GetDirectoryName()}");
//				Console.WriteLine();

//				if (SIO.File.Exists($"{nunit2ResultFile}"))
//					Console.WriteLine("  SUCCESS: NUnit2 Test Result FOUND");
//				else
//					Console.WriteLine("  FAILED: NUnit2 TestResult NOT FOUND");
//				Console.WriteLine();
//			}
//		}
//	}
//});

//////////////////////////////////////////////////////////////////////
// EXECUTION
//////////////////////////////////////////////////////////////////////

Build.Run();
