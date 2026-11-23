import { HttpResourceRef } from '@angular/common/http';
import { linkedSignal, Signal } from '@angular/core';

/**
 * The resource's value, but while a new request loads (another product, another pack size) it keeps the previous
 * value instead of going blank, so the page stays in place under a loading indicator. An error clears it.
 */
export function keepWhileLoading<T>(resource: HttpResourceRef<T | undefined>): Signal<T | undefined> {
  return linkedSignal<{ value: T | undefined; loading: boolean }, T | undefined>({
    source: () => ({ value: resource.hasValue() ? resource.value() : undefined, loading: resource.isLoading() }),
    computation: (current, previous) => current.value ?? (current.loading ? previous?.value : undefined),
  }).asReadonly();
}
