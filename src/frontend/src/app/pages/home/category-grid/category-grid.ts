import { NgOptimizedImage } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CategoriesApi } from '../../../core/api/categories-api';

/** Tile backgrounds from the design, assigned in order. Presentation only, not part of the API. */
const TILE_COLORS = ['#E3F2E8', '#FFEEDB', '#FFF4D4', '#E5EEF8', '#EFEAF9', '#FCE9E6', '#E1F3F1', '#EDF3E3'];

/** "Обирай категорію товарів" grid; data from GET /api/v1/categories. */
@Component({
  selector: 'app-category-grid',
  imports: [RouterLink, NgOptimizedImage],
  templateUrl: './category-grid.html',
  styleUrl: './category-grid.css',
})
export class CategoryGrid {
  protected readonly categories = inject(CategoriesApi).list();

  protected readonly placeholders = Array.from({ length: 8 }, (_, index) => index);

  protected tileColor(index: number): string {
    return TILE_COLORS[index % TILE_COLORS.length];
  }
}
