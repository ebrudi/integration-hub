/** CSV metadata export: quote every field and neutralize spreadsheet formulas. */
export function metadataCsv(rows:readonly (readonly string[])[]):string {
 return '\uFEFF'+rows.map(row=>row.map(value=>'"'+value.replace(/^(\s*[=+@-]|[\t\r\n])/g,"'$&").replace(/"/g,'""')+'"').join(',')).join('\r\n');
}
