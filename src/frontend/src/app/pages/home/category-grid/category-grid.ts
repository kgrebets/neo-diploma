import { NgOptimizedImage } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CategoriesApi } from '../../../core/api/categories-api';
import { categoryColor } from '../../../shared/format/category-colors';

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

  protected readonly tileColor = categoryColor;
}
