// The lines of a C# snippet file (example-app/Snippets/) that sit between
// `#region <name>` and its `#endregion`, for the pages to show.

const OPEN = /^\s*#region\s+(\S+)/;
const CLOSE = /^\s*#endregion\b/;

/** The named regions, each dedented, separated by a blank line. */
export function region(source, ...names) {
  const lines = source.split(/\r?\n/);
  return names.map((name) => one(lines, name)).join('\n\n');
}

function one(lines, name) {
  const start = lines.findIndex((line) => line.match(OPEN)?.[1] === name);
  if (start === -1) throw new Error(`No #region ${name} in the snippet file.`);

  const body = [];
  let depth = 1;
  for (const line of lines.slice(start + 1)) {
    // Regions nested inside are shown; their markers are not.
    if (OPEN.test(line)) depth += 1;
    else if (CLOSE.test(line)) depth -= 1;
    else body.push(line);

    // The compiler refuses a region left open, so the depth always gets back to 0.
    if (depth === 0) break;
  }
  return dedent(body);
}

function dedent(lines) {
  const indents = lines.filter((line) => line.trim()).map((line) => line.length - line.trimStart().length);
  const indent = Math.min(...indents);
  return lines.map((line) => line.slice(indent)).join('\n');
}
