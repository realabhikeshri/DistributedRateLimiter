import http from 'k6/http';
import { check } from 'k6';

/*export const options = {
    scenarios: {
        burst: {
            executor: 'constant-arrival-rate',
            rate: 500,
            timeUnit: '1s',
            duration: '10s',
            preAllocatedVUs: 1000,
            maxVUs: 2000,
        },
    },
};*/

export const options = {
    scenarios: {
        ramp: {
            executor: "ramping-arrival-rate",
            startRate: 50,
            timeUnit: "1s",
            stages: [
                { target: 100, duration: "10s" },
                { target: 200, duration: "10s" },
                { target: 300, duration: "10s" },
                { target: 400, duration: "10s" },
                { target: 500, duration: "10s" },
            ],
            preAllocatedVUs: 1000,
            maxVUs: 2000,
        },
    },
};

export default function () {
    // Simulate 1000 different users
    const userId = Math.floor(Math.random() * 1000);

    const res = http.get('http://localhost:5000/api/test', {
        headers: {
            'X-Client-Id': `user-${userId}`
        }
    });

    check(res, {
        'status is 200 or 429': (r) => r.status === 200 || r.status === 429,
    });
}