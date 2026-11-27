import fs from "node:fs";
import path from "node:path";
import { execFileSync } from "node:child_process";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../../..");

const unityEditorData =
  process.env.UNITY_EDITOR_DATA ||
  "D:\\Unity\\Editors\\6000.3.29f1\\Editor\\Data";
const dotnetExe = path.join(unityEditorData, "NetCoreRuntime", "dotnet.exe");
const cscDll = path.join(unityEditorData, "DotNetSdkRoslyn", "csc.dll");
const netCoreRefDir = path.join(
  unityEditorData,
  "NetCoreRuntime",
  "shared",
  "Microsoft.NETCore.App",
  "6.0.21"
);

const buildDir = path.join(__dirname, "build");
fs.mkdirSync(buildDir, { recursive: true });

const coreDir = path.join(
  repoRoot,
  "unity",
  "games",
  "game_021_carrom_clash",
  "Assets",
  "Scripts",
  "Core"
);

const sources = [
  path.join(coreDir, "CarromFixedMath.cs"),
  path.join(coreDir, "CarromEngine.cs"),
  path.join(coreDir, "CarromTrickShotCatalog.cs"),
  path.join(__dirname, "CarromParityRunner.cs"),
];

const outDll = path.join(buildDir, "CarromParityRunner.dll");
const runtimeConfigPath = path.join(buildDir, "CarromParityRunner.runtimeconfig.json");

const refs = [
  "System.Private.CoreLib.dll",
  "System.Runtime.dll",
  "System.Console.dll",
  "System.Collections.dll",
].map((name) => `-r:${path.join(netCoreRefDir, name)}`);

execFileSync(
  dotnetExe,
  [
    cscDll,
    "-nologo",
    "-target:exe",
    "-optimize+",
    `-out:${outDll}`,
    ...refs,
    ...sources,
  ],
  { stdio: "inherit" }
);

fs.writeFileSync(
  runtimeConfigPath,
  JSON.stringify(
    {
      runtimeOptions: {
        tfm: "net6.0",
        framework: {
          name: "Microsoft.NETCore.App",
          version: "6.0.21",
        },
      },
    },
    null,
    2
  )
);

const jsonOut = execFileSync(dotnetExe, [outDll], {
  encoding: "utf-8",
  maxBuffer: 16 * 1024 * 1024,
}).trim();

const outJsonPath = path.join(buildDir, "csharp_parity_report.json");
fs.writeFileSync(outJsonPath, jsonOut, "utf-8");

if (process.argv.includes("--stdout")) {
  process.stdout.write(jsonOut);
} else {
  const parsed = JSON.parse(jsonOut);
  const totalShots = parsed.reduce((acc, s) => acc + s.shots.length, 0);
  console.log(
    `C# Parity Runner OK: ${parsed.length} scenarios, ${totalShots} total shots -> ${outJsonPath}`
  );
}
