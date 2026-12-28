import fs from "node:fs";
import path from "node:path";
import { createRequire } from "node:module";

const require = createRequire(import.meta.url);
const validator = require("gltf-validator");

async function main() {
  const files = process.argv.slice(2);
  if (files.length === 0) throw new Error("Pass one or more GLB paths.");

  for (const file of files) {
    const bytes = fs.readFileSync(file);
    const report = await validator.validateBytes(new Uint8Array(bytes), {
      uri: path.basename(file),
      format: "glb",
      writeTimestamp: false,
      maxIssues: 10000
    });

    const output = file + ".gltf-validator.json";
    fs.writeFileSync(output, JSON.stringify(report, null, 2) + "\n");

    const issues = report.issues || {};
    const errors = issues.numErrors || 0;
    const warnings = issues.numWarnings || 0;
    const infos = issues.numInfos || 0;

    console.log(JSON.stringify({ file, errors, warnings, infos, output }));
    if (errors > 0) {
      throw new Error(file + ": Khronos glTF Validator found " + errors + " error(s).");
    }
  }
}

main().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
