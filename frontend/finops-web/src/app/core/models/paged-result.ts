/** Mirrors the API's PagedResult envelope; every list endpoint returns this shape. */
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export const emptyPage = <T>(pageSize = 25): PagedResult<T> => ({
  items: [],
  page: 1,
  pageSize,
  totalCount: 0,
  totalPages: 0,
});
