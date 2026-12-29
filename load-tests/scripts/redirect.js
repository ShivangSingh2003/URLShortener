import http from 'k6/http';
import { check } from 'k6';

const baseUrl = __ENV.BASE_URL || 'https://localhost:7041';
const shortCode = __ENV.SHORT_CODE;

export const options = {
  insecureSkipTLSVerify: true, // local dev certificate only
  vus: Number(__ENV.VUS || 10),
  duration: __ENV.DURATION || '1m',
};

export function setup() {
  if (!shortCode) {
    throw new Error('Pass a short code: -e SHORT_CODE=yourCode');
  }
}

export default function () {
  const res = http.get(`${baseUrl}/${shortCode}`, {
    redirects: 0, // never follow through to the real destination
    tags: { name: 'redirect' },
  });
  check(res, { 'is 302': (r) => r.status === 302 });
}