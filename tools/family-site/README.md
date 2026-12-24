# The family's website

A small website to open on any phone, tablet or computer. The front page plays **Little Lights**. A second page shows each new 3D model beside today's: drag across the picture to compare them.

Railway hosts it from the `family-site` branch, at **[space-dragon-production.up.railway.app](https://space-dragon-production.up.railway.app)**. Anyone with the link can open it, and search engines are asked to skip it.

## How it stays current

**New models appear on their own.** The [asset workshop](../asset-workshop/README.md) adds the newest pictures to the `family-site` branch after every run. The models page asks GitHub for them each time it's opened. If GitHub doesn't answer, it shows the ones it was built with.

**Games change only on purpose.** [toys.json](toys.json) names one exact, checked file for each toy, and the build stops if the file is any different. To publish a newer version:

1. Play it first. Then change its `commit` and `sha256`, and let the workshop run.
2. In Railway, open **Space Dragon → space-dragon** and choose **Deploy Latest Commit**. Railway isn't connected to this repository's updates, so it doesn't notice new commits by itself.

## What it costs

A few cents a month. The service is capped at a quarter gigabyte of memory and half a processor, and it sleeps when nobody's using it. The cap matters: the whole Railway account stops at $10 of use a month, and Paul's other projects share that limit.

## Try it on this computer

```sh
python3 tools/family-site/build.py <workshop's look folder> <workshop's make folder> artifacts/family-site
python3 -m http.server --directory artifacts/family-site 8080   # then open http://localhost:8080
```

## What belongs here

- Things the family can play, and pictures of ordinary objects.
- Never: photos, voices, a family likeness, play notes about the kids, keys or passwords.
- Paul decides what else goes on it. The older browser games aren't here yet. The town drive uses the real house and street, so that one is his call.
