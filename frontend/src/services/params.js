/** Removes empty values so they are not sent as "?search=&categoryId=". */
export function cleanParams(params = {}) {
  return Object.fromEntries(
    Object.entries(params).filter(([, value]) => value !== '' && value !== null && value !== undefined && value !== false),
  )
}
