import api from '@/lib/axios';

export interface Place {
    id: string;
    name: string;
}

let cities: Promise<Place[]> | null = null;
const districts = new Map<string, Promise<Place[]>>();

/** Cities and districts change rarely, so each list is fetched once per page load. */
export function getCities(): Promise<Place[]> {
    cities ??= api.get<Place[]>('/system-reference/cities').then((r) => r.data).catch((e) => {
        cities = null;
        throw e;
    });
    return cities;
}

export function getDistricts(cityId: string): Promise<Place[]> {
    let list = districts.get(cityId);
    if (!list) {
        list = api.get<Place[]>(`/system-reference/cities/${cityId}/districts`).then((r) => r.data).catch((e) => {
            districts.delete(cityId);
            throw e;
        });
        districts.set(cityId, list);
    }
    return list;
}
