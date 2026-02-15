import http from 'k6/http';

export const options = {
    vus: 200,
    duration: '30s',
};

export default function () {
    const userId = `user-${__VU}`;

    http.get('http://localhost:5000/api/test', {
        headers: {
            'X-Client-Id': userId
        }
    });
}