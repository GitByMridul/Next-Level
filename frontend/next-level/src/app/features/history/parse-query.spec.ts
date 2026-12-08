import { convertToParamMap } from '@angular/router';

import { parseQuery } from './history-page';

describe('parseQuery', () => {
  it('uses defaults for an empty URL', () => {
    expect(parseQuery(convertToParamMap({}))).toEqual({
      skip: 0, take: 20, sort: 'DateDesc', category: null, from: null, to: null,
    });
  });

  it('reads valid values', () => {
    const query = parseQuery(convertToParamMap({ skip: '40', take: '50', sort: 'XpDesc', category: 'Mind', from: '2026-12-01' }));

    expect(query).toEqual({ skip: 40, take: 50, sort: 'XpDesc', category: 'Mind', from: '2026-12-01', to: null });
  });

  it('ignores invalid values instead of sending them to the API', () => {
    const query = parseQuery(convertToParamMap({ skip: '-5', take: '999', sort: 'Random', category: 'Magic' }));

    expect(query).toEqual({ skip: 0, take: 20, sort: 'DateDesc', category: null, from: null, to: null });
  });
});
