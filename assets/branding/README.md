The studies compare an open relay loop, an R with a folded arrow and paired device frames. The R loses its arrow at small sizes and the device frames crowd the central handoff. The selected loop uses two rounded paths with open counters. Use master.svg on light backgrounds, dark.svg on dark surfaces and mono.svg for single ink.

## Transfer screenshots and social preview

The two pairs of screenshots come from TransferRelay 1.1.1 running in Avalonia headless mode and Chromium at a mobile viewport. The captures use sample files, a demonstration PC name, example paths and an address reserved for documentation. The QR codes encode an informational message. Both transfers were checked against the original bytes.

Serve the project root locally and open `assets/branding/social-preview.html` at 1280 × 640 CSS pixels with a device scale factor of 2 for the 2560 × 1280 social PNG. Use lossless PNG compression to stay under 1 MB. For the README images, use the same template at 1280 × 704 CSS pixels with a device scale factor of 2. Append `#receive` for phone to PC or `#share` for PC to phone. Capture with a transparent background and export as lossless WebP. Both layouts use the same CSS device frames as the social preview, with extra space to keep both screens unobstructed.

The social card uses a 2× Avalonia capture on the app’s ivory background and the mobile browser capture in CSS device frames. The display font is a Latin subset of [DM Sans](https://github.com/google/fonts/tree/main/ofl/dmsans) at optical size 48, weights 400–800, under the [SIL Open Font License](../../licenses/OFL.txt).
