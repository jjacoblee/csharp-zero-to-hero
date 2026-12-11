# Thin wrapper over scripts/course.sh so both `make test M=07` and
# `scripts/course.sh test 07` work. Run `make` or `make help` for the list.
#
#   M      module number, e.g. M=07
#   EX     exercise number within the module, e.g. EX=3
#   BENCH  benchmark filter, e.g. BENCH='*Hex*'

COURSE := ./scripts/course.sh
.DEFAULT_GOAL := help

.PHONY: help list examples test solutions watch progress \
        restore build test-all verify clean rebuild format format-check outdated vulnerable info \
        run capstone-test docker-build docker-up bench

help list progress restore build test-all verify clean rebuild format format-check outdated vulnerable info run capstone-test docker-build docker-up:
	@$(COURSE) $@

examples solutions watch:
	@$(COURSE) $@ $(M)

test:
	@$(COURSE) test $(M) $(EX)

bench:
	@$(COURSE) bench $(BENCH)

# Shortcuts: `make test-07`, `make examples-07`, `make solutions-07`, `make watch-07`
test-%:
	@$(COURSE) test $*
examples-%:
	@$(COURSE) examples $*
solutions-%:
	@$(COURSE) solutions $*
watch-%:
	@$(COURSE) watch $*
