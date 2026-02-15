import http from 'k6/http';
import { check } from 'k6';

export const options = {
    vus: 100,
    duration: '1m',
};

export default function () {
    const res = http.get('http://localhost:5000/api/test', {
        headers: {
            'X-Client-Id': 'steady-user'
        }
    });

    check(res, {
        'valid status': (r) => r.status === 200 || r.status === 429,
    });
}