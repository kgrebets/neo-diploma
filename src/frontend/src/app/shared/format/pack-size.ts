import { Pipe, PipeTransform } from '@angular/core';
import { PackSize, PackUnit, UnitPriceBase } from '../../core/models/api.models';

const UNIT_LABELS: Record<PackUnit | UnitPriceBase, string> = {
  kg: 'кг',
  g: 'г',
  l: 'л',
  ml: 'мл',
  pcs: 'шт',
};

const numberFormat = new Intl.NumberFormat('uk-UA', { maximumFractionDigits: 2 });

/** Short Ukrainian unit label: kg → «кг». */
export function unitLabel(unit: PackUnit | UnitPriceBase): string {
  return UNIT_LABELS[unit];
}

/** Pack size label: { 1.5, kg } → «1,5 кг» (non-breaking space). */
export function formatPackSize(packSize: PackSize): string {
  return `${numberFormat.format(packSize.value)} ${unitLabel(packSize.unit)}`;
}

@Pipe({ name: 'packSize' })
export class PackSizePipe implements PipeTransform {
  transform(packSize: PackSize): string {
    return formatPackSize(packSize);
  }
}
