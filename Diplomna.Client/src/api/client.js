// Small fetch wrapper for the ASP.NET API.
// The auth cookie is HttpOnly, so JavaScript never touches it: the browser sends it automatically.

export class ApiError extends Error {
  constructor(status, message, fieldErrors = {}) {
    super(message);
    this.status = status;
    // { userName: ['...'], email: ['...'], '': ['general error'] }
    this.fieldErrors = fieldErrors;
  }
}

let unauthorizedHandler = null;

/** Called whenever the API answers 401 (e.g. the cookie expired). */
export function setUnauthorizedHandler(handler) {
  unauthorizedHandler = handler;
}

// ASP.NET returns keys like "UserName" or "$.userName"; make them match our camelCase form fields.
function normalizeFieldErrors(errors) {
  const result = {};
  for (const [key, messages] of Object.entries(errors ?? {})) {
    const clean = key.replace(/^\$\.?/, '');
    const field = clean ? clean[0].toLowerCase() + clean.slice(1) : '';
    result[field] = [...(result[field] ?? []), ...messages];
  }
  return result;
}

/**
 * `body` is sent as JSON; `formData` (a FormData, e.g. a file upload) is sent as multipart instead.
 */
export async function request(url, { method = 'GET', body, formData, skipUnauthorizedHandler = false } = {}) {
  const isJsonBody = body !== undefined && !formData;
  const response = await fetch(url, {
    method,
    credentials: 'same-origin',
    // For FormData the browser sets the multipart Content-Type (with its boundary) itself.
    headers: isJsonBody ? { 'Content-Type': 'application/json' } : undefined,
    body: formData ?? (isJsonBody ? JSON.stringify(body) : undefined),
  });

  if (response.status === 204) {
    return null;
  }

  const isJson = response.headers.get('content-type')?.includes('json');
  const data = isJson ? await response.json() : null;

  if (!response.ok) {
    if (response.status === 401 && !skipUnauthorizedHandler && unauthorizedHandler) {
      unauthorizedHandler();
    }

    const fieldErrors = normalizeFieldErrors(data?.errors);
    const message =
      data?.detail ??
      (Object.keys(fieldErrors).length ? 'Please fix the errors below.' : null) ??
      data?.title ??
      `Request failed (${response.status}).`;

    throw new ApiError(response.status, message, fieldErrors);
  }

  return data;
}
