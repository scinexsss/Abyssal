# Professional Software Engineering Standards

These rules and standards apply to every session.

## Core philosophy

- Treat this project as a commercial-quality game intended for long-term development.
- Prioritize maintainability, scalability, reliability, readability and performance.
- Follow established software engineering practices, including SOLID, DRY, KISS and YAGNI, where appropriate.
- Avoid unnecessary abstractions, overengineering and premature optimization.
- Never sacrifice architectural integrity for a quick implementation.

## Code organization

- Organize files by feature, responsibility and subsystem.
- Follow consistent naming conventions throughout the project.
- Prefer composition over inheritance.
- Maintain clear separation between simulation, gameplay, rendering, UI and data.
- Avoid monolithic scripts, circular dependencies and excessive global state.
- Each module should have a clearly defined responsibility and interface.

## Strict anti-bloat policy

- Inspect existing implementations before creating new systems.
- Reuse and improve existing functionality instead of duplicating it.
- Maintain a single authoritative implementation for each system.
- When replacing functionality, migrate its references and remove obsolete implementations after verifying they are no longer required.
- Do not leave abandoned scripts, unused imports, dead functions, redundant assets or temporary debugging code.
- Do not introduce compatibility layers unless they are genuinely required.
- Never create unnecessary files simply to demonstrate progress.

## Implementation workflow

Before implementing a feature:

1. Inspect the relevant codebase.
2. Identify existing systems and dependencies.
3. Determine the simplest maintainable solution.
4. Identify potential conflicts and performance implications.

After implementation:

1. Review all modified files.
2. Verify integration with existing systems.
3. Remove obsolete code introduced or replaced by the change.
4. Run relevant tests, builds and static analysis.
5. Update affected documentation.
6. Report unresolved issues honestly.

## Simulation architecture

- Separate simulation state from visual representation.
- Use a consistent simulation timestep where appropriate.
- Design independent but interoperable subsystems for atmosphere, pressure, temperature, liquids, electricity, ventilation and structural integrity.
- Avoid creating an independent per-frame update loop for every simulated tile.
- Use efficient spatial data structures, batching and active-region processing where justified.
- Maintain conservation of resources where required by the simulation.
- Support reproducible simulation tests and seeded randomness.

## Data-driven design

- Store machine definitions, recipes, resource properties, skill trees and balancing values in structured data.
- Avoid hardcoding gameplay values throughout source files.
- Allow content to be added without rewriting core systems.
- Maintain a single source of truth for shared configuration.

## Performance

- Consider the performance implications of every major system.
- Avoid unnecessary allocations, repeated calculations and expensive searches inside frequently executed loops.
- Profile before performing complex optimizations.
- Ensure systems can scale to larger colonies, maps and populations.

## Error handling

- Investigate root causes instead of masking symptoms.
- Never silently suppress errors.
- Do not fabricate APIs, dependencies or engine functionality.
- Do not claim that code works unless it has been appropriately verified.
- Clearly report any testing limitations.

## User interface

- Maintain a consistent visual design system.
- Use reusable UI components.
- Keep presentation logic separate from simulation logic.
- Avoid unnecessary gradients, decorative panels, excessive rounding, clutter and generic AI-generated design patterns.
- Preserve the established visual identity unless explicitly instructed otherwise.

## Version control

- Use focused, understandable changes.
- Avoid modifying unrelated files.
- Preserve existing user changes.
- Never perform destructive Git operations without explicit approval.
- Keep generated files, caches and temporary artifacts out of version control.

## Documentation

- Document architectural decisions and important system interfaces.
- Explain why complex logic exists rather than restating what the code does.
- Keep documentation synchronized with implementation.
- Do not generate unnecessary reports or repetitive documentation.

## Definition of done

A feature is complete only when it is integrated, maintainable, appropriately tested, documented where necessary, and free of unnecessary duplicate or obsolete code.
