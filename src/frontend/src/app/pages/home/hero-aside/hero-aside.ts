import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Side column of the promo row: store deals banner and the "how it works" steps. */
@Component({
  selector: 'app-hero-aside',
  imports: [RouterLink],
  templateUrl: './hero-aside.html',
  styleUrl: './hero-aside.css',
})
export class HeroAside {}
