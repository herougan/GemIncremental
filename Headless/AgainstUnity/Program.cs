using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp;
// Compiles the game against Unity's own published C# source instead of the stand-ins in Stubs/, so a wrong name, a
// wrong signature or an ambiguous one shows up without the Editor. Nothing is built: the compiler only reports what it
// finds in our files. Run it through run.sh.
//   <game root> <folder of the sources> <player|editor>
string game=args[0], source=args[1], unity=source+"/engine"; bool editor=args[2]=="editor";
var bcl=Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".nuget/packages/netstandard.library.ref/2.1.0/ref/netstandard2.1"),"*.dll").Select(f=>(MetadataReference)MetadataReference.CreateFromFile(f)).ToList();
string[] syms="UNITY_6000;UNITY_6000_5;UNITY_6000_0_OR_NEWER;UNITY_6000_1_OR_NEWER;UNITY_6000_2_OR_NEWER;UNITY_6000_3_OR_NEWER;UNITY_6000_4_OR_NEWER;UNITY_6000_5_OR_NEWER;UNITY_2017_1_OR_NEWER;UNITY_2019_1_OR_NEWER;UNITY_2019_3_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2021_2_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2022_2_OR_NEWER;UNITY_2023_1_OR_NEWER;UNITY_2023_2_OR_NEWER;UNITY_2023_3_OR_NEWER;UNITY_STANDALONE;UNITY_STANDALONE_WIN;ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER;NET_STANDARD_2_1;NET_STANDARD;CSHARP_7_3_OR_NEWER;ENABLE_MONO;TEXTCORE_1_0_OR_NEWER;URP_COMPATIBILITY_MODE".Split(';');
var defs=syms.ToList(); if(editor){defs.Add("UNITY_EDITOR");defs.Add("UNITY_EDITOR_WIN");}
CSharpCompilation Make(string name,IEnumerable<string> files,LanguageVersion lang,IEnumerable<MetadataReference> refs,IEnumerable<string> d)=>CSharpCompilation.Create(name,files.AsParallel().Select(f=>CSharpSyntaxTree.ParseText(File.ReadAllText(f),new CSharpParseOptions(lang,DocumentationMode.None,SourceCodeKind.Regular,d),f)),refs,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,allowUnsafe:true));
IEnumerable<string> Cs(string dir)=>Directory.Exists(dir)?Directory.GetFiles(dir,"*.cs",SearchOption.AllDirectories):new string[0];
var engineFiles=Cs(unity+"/Runtime").Concat(Cs(unity+"/Modules").Where(f=>!System.Text.RegularExpressions.Regex.IsMatch(f,"/Modules/[^/]*Editor[^/]*/|/Editor/|/Tests/")));
var engine=Make("UnityEngine",engineFiles,LanguageVersion.Preview,bcl,defs);
// The published source leaves this one out, and [RuntimeInitializeOnLoadMethod] derives from it.
if(engine.GetTypeByMetadataName("UnityEngine.Scripting.PreserveAttribute")==null) engine=engine.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace UnityEngine.Scripting { public class PreserveAttribute : System.Attribute { } }",new CSharpParseOptions(LanguageVersion.Preview,DocumentationMode.None,SourceCodeKind.Regular,defs)));
var refs=bcl.Append(engine.ToMetadataReference()).ToList();
if(editor){ var ed=Make("UnityEditor",Cs(unity+"/Editor/Mono").Concat(Cs(unity+"/Modules").Where(f=>System.Text.RegularExpressions.Regex.IsMatch(f,"/Modules/[^/]*Editor[^/]*/|/Editor/"))),LanguageVersion.Preview,refs,defs); refs.Add(ed.ToMetadataReference()); }
string packages=source+"/graphics/Packages/com.unity.render-pipelines.";
foreach(var (name,dirs) in new[]{ ("Unity.RenderPipelines.Core",new[]{packages+"core/Runtime"}), ("Unity.RenderPipelines.Universal",new[]{packages+"universal-config",packages+"universal/Runtime"}), ("Unity.InputSystem",new[]{source+"/input/Packages/com.unity.inputsystem/InputSystem"}) })
 refs.Add(Make(name,dirs.SelectMany(Cs).Where(f=>!f.Contains("/Tests/")&&!f.Contains("/Editor/")),LanguageVersion.Preview,refs,defs).ToMetadataReference());
// The localization package has no public source, and only the old demo's SkillPlan uses it.
refs.Add(CSharpCompilation.Create("Unity.Localization",new[]{CSharpSyntaxTree.ParseText("namespace UnityEngine.Localization { [System.Serializable] public class LocalizedString { public System.Collections.Generic.IList<object> Arguments { get; set; } public string GetLocalizedString() => null; } }")},refs,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference());
var mine=Make("Assembly-CSharp",Cs(game+"/Assets/Scripts").Where(f=>!f.Contains("/Editor/")),LanguageVersion.CSharp9,refs,defs);
int wrong=0;
void Report(CSharpCompilation c){ var all=c.SyntaxTrees.AsParallel().SelectMany(t=>c.GetSemanticModel(t).GetDiagnostics()).Where(x=>x.Severity==DiagnosticSeverity.Error||x.Id is "CS0618" or "CS0619" or "CS0612").Distinct().ToList();
 wrong+=all.Count(x=>x.Severity==DiagnosticSeverity.Error);
 Console.WriteLine($"{c.AssemblyName}: {all.Count(x=>x.Severity==DiagnosticSeverity.Error)} errors, {all.Count(x=>x.Severity!=DiagnosticSeverity.Error)} obsolete"); foreach(var g in all.OrderBy(x=>x.Severity).ThenBy(x=>x.Location.SourceTree.FilePath).Take(120)) Console.WriteLine($"{g.Id} {g.Location.SourceTree.FilePath.Replace(game+"/Assets/Scripts/","")}:{g.Location.GetLineSpan().StartLinePosition.Line+1} {g.GetMessage()}"); }
Report(mine);
if(editor) Report(Make("Assembly-CSharp-Editor",Cs(game+"/Assets/Scripts").Where(f=>f.Contains("/Editor/")),LanguageVersion.CSharp9,refs.Append(mine.ToMetadataReference()),defs));
// Unity's "missing" and destroyed objects equal null but aren't: ?. and ?? go straight past them. Fine on something that
// is only ever really null, so this is a list to read, not a list of mistakes.
if(args.Contains("nulls")) {
 var obj=mine.GetTypeByMetadataName("UnityEngine.Object"); var mono=mine.GetTypeByMetadataName("UnityEngine.MonoBehaviour"); var so=mine.GetTypeByMetadataName("UnityEngine.ScriptableObject");
 bool Is(ITypeSymbol t,INamedTypeSymbol b){ for(;t!=null;t=t.BaseType) if(SymbolEqualityComparer.Default.Equals(t,b)) return true; return t is ITypeParameterSymbol; }
 var found=new List<string>();
 foreach(var tree in mine.SyntaxTrees){ var m=mine.GetSemanticModel(tree); string rel=tree.FilePath.Replace(game+"/Assets/Scripts/","");
  void Say(string k,SyntaxNode n)=>found.Add($"{k} {rel}:{n.GetLocation().GetLineSpan().StartLinePosition.Line+1} {n.ToString().Split('\n')[0]}");
  foreach(var n in tree.GetRoot().DescendantNodes()){
   if(n is Microsoft.CodeAnalysis.CSharp.Syntax.ConditionalAccessExpressionSyntax ca && Is(m.GetTypeInfo(ca.Expression).Type,obj)) Say("FAKENULL ?.",n);
   if(n is Microsoft.CodeAnalysis.CSharp.Syntax.BinaryExpressionSyntax be && be.IsKind(SyntaxKind.CoalesceExpression) && Is(m.GetTypeInfo(be.Left).Type,obj)) Say("FAKENULL ??",n);
   if(n is Microsoft.CodeAnalysis.CSharp.Syntax.AssignmentExpressionSyntax ae && ae.IsKind(SyntaxKind.CoalesceAssignmentExpression) && Is(m.GetTypeInfo(ae.Left).Type,obj)) Say("FAKENULL ??=",n);
   if(n is Microsoft.CodeAnalysis.CSharp.Syntax.ObjectCreationExpressionSyntax oc && m.GetTypeInfo(oc).Type is {} t && (Is(t,mono)||Is(t,so))) Say("NEW",n);
  } }
 Console.WriteLine($"suspicious: {found.Count}"); foreach(var x in found.Distinct().OrderBy(x=>x)) Console.WriteLine(x);
}
return Math.Min(wrong,100);
