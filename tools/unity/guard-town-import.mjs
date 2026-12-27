// SD-110. Frozen browser references can still be verified or compared.
// Regenerating a baseline is an explicit authoring action outside the build.
export function guardTownImport(args) {
  if (args.includes('--verify') || args.includes('--import-browser-reference')) return;
  throw new Error('Unity owns Town Drive. Use --verify for comparison or --import-browser-reference to deliberately regenerate the legacy baseline. Review the diff before accepting it.');
}
